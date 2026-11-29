using AutoWorkshop.Api.Domain.Entities;
using AutoWorkshop.Api.Domain.Exceptions;
using AutoWorkshop.Api.Repositories;
using AutoWorkshop.Api.Services;
using AutoWorkshop.Contracts.Customers;
using Microsoft.Extensions.Logging;
using NSubstitute;

namespace AutoWorkshop.Tests.Services;

// Ügyfél service egységtesztek mockolt repository-val (CRUD, Trim, e-mail és hosszkorlátok)
public sealed class CustomerServiceTests
{
    private readonly ICustomerRepository _customerRepository = Substitute.For<ICustomerRepository>();
    private readonly ILogger<CustomerService> _logger = Substitute.For<ILogger<CustomerService>>();

    private CustomerService CreateSut() => new(_customerRepository, _logger);

    [Fact]
    public void NullRepository_Constructor_ThrowsArgumentNullException()
    {
        // Arrange
        ICustomerRepository? repository = null;

        // Act
        Action act = () => _ = new CustomerService(repository!, _logger);

        // Assert
        Assert.Throws<ArgumentNullException>(act);
    }

    [Fact]
    public void NullLogger_Constructor_ThrowsArgumentNullException()
    {
        // Arrange
        ILogger<CustomerService>? logger = null;

        // Act
        Action act = () => _ = new CustomerService(_customerRepository, logger!);

        // Assert
        Assert.Throws<ArgumentNullException>(act);
    }

    [Fact]
    public async Task ExistingCustomers_GetAllAsync_ReturnsMappedDtos()
    {
        // Arrange
        IReadOnlyList<Customer> entities =
        [
            new Customer
            {
                Id = 1,
                FullName = "Kovács Péter",
                Address = "4024 Debrecen, Piac u. 12.",
                Email = "kovacs.peter@pelda.hu"
            },
            new Customer
            {
                Id = 2,
                FullName = "Nagy Eszter",
                Address = "1051 Budapest, Sas u. 4.",
                Email = "nagy.eszter@pelda.hu"
            }
        ];
        _customerRepository.GetAllAsync(Arg.Any<CancellationToken>()).Returns(entities);
        CustomerService sut = CreateSut();

        // Act
        IReadOnlyList<CustomerDto> result = await sut.GetAllAsync();

        // Assert
        Assert.Equal(2, result.Count);
        Assert.Equal(new CustomerDto(1, "Kovács Péter", "4024 Debrecen, Piac u. 12.", "kovacs.peter@pelda.hu"), result[0]);
        Assert.Equal(new CustomerDto(2, "Nagy Eszter", "1051 Budapest, Sas u. 4.", "nagy.eszter@pelda.hu"), result[1]);
    }

    [Fact]
    public async Task NoCustomers_GetAllAsync_ReturnsEmptyList()
    {
        // Arrange
        _customerRepository.GetAllAsync(Arg.Any<CancellationToken>()).Returns(Array.Empty<Customer>());
        CustomerService sut = CreateSut();

        // Act
        IReadOnlyList<CustomerDto> result = await sut.GetAllAsync();

        // Assert
        Assert.Empty(result);
    }

    [Fact]
    public async Task ExistingCustomer_GetByIdAsync_ReturnsMappedDto()
    {
        // Arrange
        Customer entity = new()
        {
            Id = 7,
            FullName = "Szabó Gábor",
            Address = "6720 Szeged, Kárász u. 8.",
            Email = "szabo.gabor@pelda.hu"
        };
        _customerRepository.GetByIdAsync(7, true, Arg.Any<CancellationToken>()).Returns(entity);
        CustomerService sut = CreateSut();

        // Act
        CustomerDto result = await sut.GetByIdAsync(7);

        // Assert
        Assert.Equal(new CustomerDto(7, "Szabó Gábor", "6720 Szeged, Kárász u. 8.", "szabo.gabor@pelda.hu"), result);
        await _customerRepository.Received(1).GetByIdAsync(7, true, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task MissingCustomer_GetByIdAsync_ThrowsEntityNotFoundException()
    {
        // Arrange
        _customerRepository.GetByIdAsync(99, true, Arg.Any<CancellationToken>()).Returns((Customer?)null);
        CustomerService sut = CreateSut();

        // Act
        EntityNotFoundException ex = await Assert.ThrowsAsync<EntityNotFoundException>(() => sut.GetByIdAsync(99));

        // Assert
        Assert.Equal(99, ex.EntityId);
    }

    [Fact]
    public async Task NullRequest_CreateAsync_ThrowsArgumentNullException()
    {
        // Arrange
        CustomerService sut = CreateSut();

        // Act
        Func<Task> act = () => sut.CreateAsync(null!);

        // Assert
        await Assert.ThrowsAsync<ArgumentNullException>(act);
    }

    [Fact]
    public async Task ValidRequestWithOuterWhitespace_CreateAsync_TrimsAndPersistsCustomer()
    {
        // Arrange
        CreateCustomerRequest request = new()
        {
            FullName = "  Tóth Bence  ",
            Address = "  4032 Debrecen, Egyetem tér 1.  ",
            Email = "  toth.bence@pelda.hu  "
        };

        _customerRepository.AddAsync(Arg.Any<Customer>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                Customer customer = callInfo.Arg<Customer>();
                customer.Id = 42;
                return customer;
            });

        CustomerService sut = CreateSut();

        // Act
        CustomerDto result = await sut.CreateAsync(request);

        // Assert
        Assert.Equal(new CustomerDto(42, "Tóth Bence", "4032 Debrecen, Egyetem tér 1.", "toth.bence@pelda.hu"), result);
        await _customerRepository.Received(1).AddAsync(
            Arg.Is<Customer>(c =>
                c.FullName == "Tóth Bence" &&
                c.Address == "4032 Debrecen, Egyetem tér 1." &&
                c.Email == "toth.bence@pelda.hu"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ExactUpperLengthBoundaries_CreateAsync_Succeeds()
    {
        // Arrange
        string maxFullName = new('A', 200);
        string maxAddress = new('B', 300);
        string maxEmail = new string('c', 245) + "@pelda.hu"; // 245 + 9 = 254

        CreateCustomerRequest request = new()
        {
            FullName = maxFullName,
            Address = maxAddress,
            Email = maxEmail
        };

        _customerRepository.AddAsync(Arg.Any<Customer>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                Customer customer = callInfo.Arg<Customer>();
                customer.Id = 50;
                return customer;
            });

        CustomerService sut = CreateSut();

        // Act
        CustomerDto result = await sut.CreateAsync(request);

        // Assert
        Assert.Equal(200, result.FullName.Length);
        Assert.Equal(300, result.Address.Length);
        Assert.Equal(254, result.Email.Length);
        await _customerRepository.Received(1).AddAsync(Arg.Any<Customer>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task NullStringFields_CreateAsync_ThrowsDomainValidationExceptionAndSkipsRepository()
    {
        // Arrange
        CreateCustomerRequest request = new()
        {
            FullName = null!,
            Address = null!,
            Email = null!
        };
        CustomerService sut = CreateSut();

        // Act
        DomainValidationException ex = await Assert.ThrowsAsync<DomainValidationException>(
            () => sut.CreateAsync(request));

        // Assert
        Assert.Contains(nameof(Customer.FullName), ex.Errors.Keys);
        Assert.Contains(nameof(Customer.Address), ex.Errors.Keys);
        Assert.Contains(nameof(Customer.Email), ex.Errors.Keys);
        await _customerRepository.DidNotReceive().AddAsync(Arg.Any<Customer>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task WhitespaceOnlyFields_CreateAsync_ThrowsDomainValidationExceptionAndSkipsRepository()
    {
        // Arrange
        CreateCustomerRequest request = new()
        {
            FullName = "   ",
            Address = "\t\n",
            Email = "   "
        };
        CustomerService sut = CreateSut();

        // Act
        DomainValidationException ex = await Assert.ThrowsAsync<DomainValidationException>(
            () => sut.CreateAsync(request));

        // Assert
        Assert.Contains(nameof(Customer.FullName), ex.Errors.Keys);
        Assert.Contains(nameof(Customer.Address), ex.Errors.Keys);
        Assert.Contains(nameof(Customer.Email), ex.Errors.Keys);
        await _customerRepository.DidNotReceive().AddAsync(Arg.Any<Customer>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("nem-email")]
    [InlineData("a@b")]
    [InlineData("a b@pelda.hu")]
    [InlineData("teszt@pelda.")]
    public async Task InvalidEmailFormat_CreateAsync_ThrowsDomainValidationExceptionAndSkipsRepository(string invalidEmail)
    {
        // Arrange
        CreateCustomerRequest request = new()
        {
            FullName = "Kiss Anna",
            Address = "4024 Debrecen, Fő u. 1.",
            Email = invalidEmail
        };
        CustomerService sut = CreateSut();

        // Act
        DomainValidationException ex = await Assert.ThrowsAsync<DomainValidationException>(
            () => sut.CreateAsync(request));

        // Assert
        Assert.Contains(nameof(Customer.Email), ex.Errors.Keys);
        await _customerRepository.DidNotReceive().AddAsync(Arg.Any<Customer>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ExceedingMaxFieldLengths_CreateAsync_ThrowsDomainValidationException()
    {
        // Arrange
        CreateCustomerRequest request = new()
        {
            FullName = new string('A', 201),
            Address = new string('B', 301),
            Email = new string('c', 246) + "@pelda.hu"
        };
        CustomerService sut = CreateSut();

        // Act
        DomainValidationException ex = await Assert.ThrowsAsync<DomainValidationException>(
            () => sut.CreateAsync(request));

        // Assert
        Assert.Contains(nameof(Customer.FullName), ex.Errors.Keys);
        Assert.Contains(nameof(Customer.Address), ex.Errors.Keys);
        Assert.Contains(nameof(Customer.Email), ex.Errors.Keys);
        await _customerRepository.DidNotReceive().AddAsync(Arg.Any<Customer>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task NullRequest_UpdateAsync_ThrowsArgumentNullException()
    {
        // Arrange
        CustomerService sut = CreateSut();

        // Act
        Func<Task> act = () => sut.UpdateAsync(1, null!);

        // Assert
        await Assert.ThrowsAsync<ArgumentNullException>(act);
    }

    [Fact]
    public async Task ExistingCustomerWithValidRequest_UpdateAsync_TrimsAndSavesChanges()
    {
        // Arrange
        Customer existing = new()
        {
            Id = 5,
            FullName = "Régi Név",
            Address = "Régi Cím 1.",
            Email = "regi@pelda.hu"
        };
        _customerRepository.GetByIdAsync(5, false, Arg.Any<CancellationToken>()).Returns(existing);

        UpdateCustomerRequest request = new()
        {
            FullName = "  Új Név  ",
            Address = "  Új Cím 99.  ",
            Email = "  uj@pelda.hu  "
        };
        CustomerService sut = CreateSut();

        // Act
        CustomerDto result = await sut.UpdateAsync(5, request);

        // Assert
        Assert.Equal(new CustomerDto(5, "Új Név", "Új Cím 99.", "uj@pelda.hu"), result);
        await _customerRepository.Received(1).UpdateAsync(existing, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task MissingCustomer_UpdateAsync_ThrowsEntityNotFoundException()
    {
        // Arrange
        _customerRepository.GetByIdAsync(123, false, Arg.Any<CancellationToken>()).Returns((Customer?)null);
        UpdateCustomerRequest request = new()
        {
            FullName = "Horváth Márk",
            Address = "9021 Győr, Baross út 5.",
            Email = "horvath.mark@pelda.hu"
        };
        CustomerService sut = CreateSut();

        // Act
        EntityNotFoundException ex = await Assert.ThrowsAsync<EntityNotFoundException>(
            () => sut.UpdateAsync(123, request));

        // Assert
        Assert.Equal(123, ex.EntityId);
        await _customerRepository.DidNotReceive().UpdateAsync(Arg.Any<Customer>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task InvalidRequest_UpdateAsync_ThrowsDomainValidationExceptionWithoutQueryingRepository()
    {
        // Arrange
        UpdateCustomerRequest request = new()
        {
            FullName = "   ",
            Address = "9021 Győr, Baross út 5.",
            Email = "rossz-email"
        };
        CustomerService sut = CreateSut();

        // Act
        DomainValidationException ex = await Assert.ThrowsAsync<DomainValidationException>(
            () => sut.UpdateAsync(5, request));

        // Assert
        Assert.Contains(nameof(Customer.FullName), ex.Errors.Keys);
        Assert.Contains(nameof(Customer.Email), ex.Errors.Keys);
        await _customerRepository.DidNotReceive().GetByIdAsync(Arg.Any<int>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
        await _customerRepository.DidNotReceive().UpdateAsync(Arg.Any<Customer>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ExistingCustomer_DeleteAsync_RemovesCustomerFromRepository()
    {
        // Arrange
        Customer existing = new()
        {
            Id = 11,
            FullName = "Farkas Dóra",
            Address = "3525 Miskolc, Széchenyi u. 3.",
            Email = "farkas.dora@pelda.hu"
        };
        _customerRepository.GetByIdAsync(11, false, Arg.Any<CancellationToken>()).Returns(existing);
        CustomerService sut = CreateSut();

        // Act
        await sut.DeleteAsync(11);

        // Assert
        await _customerRepository.Received(1).DeleteAsync(existing, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task MissingCustomer_DeleteAsync_ThrowsEntityNotFoundExceptionAndSkipsDelete()
    {
        // Arrange
        _customerRepository.GetByIdAsync(404, false, Arg.Any<CancellationToken>()).Returns((Customer?)null);
        CustomerService sut = CreateSut();

        // Act
        EntityNotFoundException ex = await Assert.ThrowsAsync<EntityNotFoundException>(() => sut.DeleteAsync(404));

        // Assert
        Assert.Equal(404, ex.EntityId);
        await _customerRepository.DidNotReceive().DeleteAsync(Arg.Any<Customer>(), Arg.Any<CancellationToken>());
    }
}
