using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;
using AutoWorkshop.Contracts.Customers;
using AutoWorkshop.Contracts.Enums;
using AutoWorkshop.Contracts.RepairJobs;
using AutoWorkshop.Contracts.Validation;
using AutoWorkshop.Tests.TestDoubles;

namespace AutoWorkshop.Tests.Validation;

// DTO validációs attribútumok, rendszámszabályok, enumok és JSON kötelezőség tesztjei
public sealed class ContractValidationTests
{
    private const int ReferenceYear = 2026;

    private static readonly JsonSerializerOptions WebJsonOptions = CreateWebJsonOptions();

    private static JsonSerializerOptions CreateWebJsonOptions()
    {
        JsonSerializerOptions options = new(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }

    private static ValidationContext CreateValidationContext(object instance, string? memberName = null)
    {
        SingleServiceProvider serviceProvider = new(typeof(TimeProvider), new FixedTimeProvider(ReferenceYear));
        return new ValidationContext(instance, serviceProvider, items: null)
        {
            MemberName = memberName
        };
    }

    private static (bool IsValid, List<ValidationResult> Results) ValidateModel(object model)
    {
        List<ValidationResult> results = [];
        ValidationContext context = CreateValidationContext(model);
        bool isValid = Validator.TryValidateObject(model, context, results, validateAllProperties: true);
        return (isValid, results);
    }

    [Theory]
    [InlineData("Kovács Péter")]
    [InlineData("  Kovács Péter  ")]
    [InlineData("A")]
    public void NonEmptyText_NotWhiteSpaceAttribute_ReturnsSuccess(string input)
    {
        // Arrange
        NotWhiteSpaceAttribute attribute = new();
        ValidationContext context = CreateValidationContext(input, "FullName");

        // Act
        ValidationResult? result = attribute.GetValidationResult(input, context);

        // Assert
        Assert.Equal(ValidationResult.Success, result);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\r\n")]
    public void NullOrWhitespaceText_NotWhiteSpaceAttribute_ReturnsValidationError(string? input)
    {
        // Arrange
        NotWhiteSpaceAttribute attribute = new();
        ValidationContext context = CreateValidationContext(new object(), "FullName");

        // Act
        ValidationResult? result = attribute.GetValidationResult(input, context);

        // Assert
        Assert.NotNull(result);
        Assert.Contains("FullName", result.MemberNames);
    }

    [Theory]
    [InlineData("teszt@pelda.hu")]
    [InlineData("nagy.janos+auto@muhely.co.hu")]
    [InlineData("  info@autoworkshop.com  ")]
    public void ValidEmails_ValidEmailAttribute_ReturnsSuccess(string email)
    {
        // Arrange
        ValidEmailAttribute attribute = new();
        ValidationContext context = CreateValidationContext(email, "Email");

        // Act
        ValidationResult? result = attribute.GetValidationResult(email, context);

        // Assert
        Assert.Equal(ValidationResult.Success, result);
        Assert.True(ValidEmailAttribute.IsValidEmail(email));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void NullOrWhitespaceEmails_ValidEmailAttribute_DefersToNotWhiteSpace(string? email)
    {
        // Arrange
        ValidEmailAttribute attribute = new();
        ValidationContext context = CreateValidationContext(new object(), "Email");

        // Act
        ValidationResult? result = attribute.GetValidationResult(email, context);

        // Assert
        Assert.Equal(ValidationResult.Success, result);
        Assert.False(ValidEmailAttribute.IsValidEmail(email));
    }

    [Theory]
    [InlineData("nem-email")]
    [InlineData("a@b")]
    [InlineData("a@b.")]
    [InlineData("a@.hu")]
    [InlineData("a@b..hu")]
    [InlineData("a b@pelda.hu")]
    [InlineData("Teszt <a@pelda.hu>")]
    [InlineData("user@domain.c")]
    [InlineData("user@-pelda.hu")]
    [InlineData("user@pelda.hu-")]
    [InlineData("user@pelda.123")]
    [InlineData("a@b@pelda.hu")]
    public void InvalidEmails_ValidEmailAttribute_ReturnsValidationError(string email)
    {
        // Arrange
        ValidEmailAttribute attribute = new();
        ValidationContext context = CreateValidationContext(new object(), "Email");

        // Act
        ValidationResult? result = attribute.GetValidationResult(email, context);

        // Assert
        Assert.NotNull(result);
        Assert.Contains("Email", result.MemberNames);
        Assert.False(ValidEmailAttribute.IsValidEmail(email));
    }

    [Fact]
    public void NonStringValue_ValidEmailAttribute_ReturnsValidationError()
    {
        // Arrange
        ValidEmailAttribute attribute = new();
        ValidationContext context = CreateValidationContext(new object(), "Email");

        // Act
        ValidationResult? result = attribute.GetValidationResult(12345, context);

        // Assert
        Assert.NotNull(result);
        Assert.Contains("Email", result.MemberNames);
    }

    [Fact]
    public void NullPlate_LicensePlateRulesNormalize_ThrowsArgumentNullException()
    {
        // Arrange
        string? plate = null;

        // Act
        Action act = () => _ = LicensePlateRules.Normalize(plate!);

        // Assert
        Assert.Throws<ArgumentNullException>(act);
    }

    [Theory]
    [InlineData("ABC-123", "ABC-123")]
    [InlineData("ZZZ-000", "ZZZ-000")]
    [InlineData("  KLM-987  ", "KLM-987")]
    public void ValidClassicPlates_LicensePlateRulesAndAttribute_SucceedAndNormalize(
        string input,
        string expectedNormalized)
    {
        // Arrange
        LicensePlateAttribute attribute = new();
        ValidationContext context = CreateValidationContext(input, "LicensePlate");

        // Act
        ValidationResult? result = attribute.GetValidationResult(input, context);
        string normalized = LicensePlateRules.Normalize(input);

        // Assert
        Assert.Equal(ValidationResult.Success, result);
        Assert.True(LicensePlateRules.IsValid(input));
        Assert.True(LicensePlateRules.IsClassicFormat(input));
        Assert.False(LicensePlateRules.IsModernFormat(input));
        Assert.Equal(expectedNormalized, normalized);
    }

    [Theory]
    [InlineData("AA BB-123", "AA BB-123")]
    [InlineData("AE CD-987", "AE CD-987")]
    [InlineData("  AA   BB-123  ", "AA BB-123")]
    public void ValidModern2022Plates_LicensePlateRulesAndAttribute_SucceedAndNormalize(
        string input,
        string expectedNormalized)
    {
        // Arrange
        LicensePlateAttribute attribute = new();
        ValidationContext context = CreateValidationContext(input, "LicensePlate");

        // Act
        ValidationResult? result = attribute.GetValidationResult(input, context);
        string normalized = LicensePlateRules.Normalize(input);

        // Assert
        Assert.Equal(ValidationResult.Success, result);
        Assert.True(LicensePlateRules.IsValid(input));
        Assert.True(LicensePlateRules.IsModernFormat(input));
        Assert.False(LicensePlateRules.IsClassicFormat(input));
        Assert.Equal(expectedNormalized, normalized);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void NullOrWhitespacePlates_LicensePlateAttribute_DefersToNotWhiteSpace(string? plate)
    {
        // Arrange
        LicensePlateAttribute attribute = new();
        ValidationContext context = CreateValidationContext(new object(), "LicensePlate");

        // Act
        ValidationResult? result = attribute.GetValidationResult(plate, context);

        // Assert
        Assert.Equal(ValidationResult.Success, result);
        Assert.False(LicensePlateRules.IsValid(plate));
        Assert.False(LicensePlateRules.IsClassicFormat(plate));
        Assert.False(LicensePlateRules.IsModernFormat(plate));
    }

    [Theory]
    [InlineData("abc-123")]
    [InlineData("aa bb-123")]
    [InlineData("AB-123")]
    [InlineData("ABCD-123")]
    [InlineData("ABC-12")]
    [InlineData("ABC-1234")]
    [InlineData("ABC123")]
    [InlineData("123-ABC")]
    [InlineData("AABB-123")]
    [InlineData("AA-BB-123")]
    [InlineData("A BB-123")]
    [InlineData("AA B-123")]
    [InlineData("AA BB-12")]
    [InlineData("AA BB-1234")]
    [InlineData("12 AB-123")]
    [InlineData("AA\tBB-123")]
    [InlineData("AA\rBB-123")]
    [InlineData("AA\nBB-123")]
    [InlineData("AA\u00A0BB-123")]
    [InlineData("\tABC-123")]
    [InlineData("  ZZ\tYY-000  ")]
    [InlineData("ÁBC-123")]
    [InlineData("ÁA BB-123")]
    public void InvalidPlates_LicensePlateAttribute_ReturnsValidationError(string plate)
    {
        // Arrange
        LicensePlateAttribute attribute = new();
        ValidationContext context = CreateValidationContext(new object(), "LicensePlate");

        // Act
        ValidationResult? result = attribute.GetValidationResult(plate, context);

        // Assert
        Assert.NotNull(result);
        Assert.Contains("LicensePlate", result.MemberNames);
        Assert.False(LicensePlateRules.IsValid(plate));
        Assert.False(LicensePlateRules.IsClassicFormat(plate));
        Assert.False(LicensePlateRules.IsModernFormat(plate));
    }

    [Theory]
    [InlineData(1900)]
    [InlineData(1995)]
    [InlineData(ReferenceYear)]
    public void ValidManufactureYears_ManufactureYearAttribute_ReturnsSuccess(int year)
    {
        // Arrange
        ManufactureYearAttribute attribute = new();
        ValidationContext context = CreateValidationContext(year, "ManufactureYear");

        // Act
        ValidationResult? result = attribute.GetValidationResult(year, context);

        // Assert
        Assert.Equal(ValidationResult.Success, result);
    }

    [Theory]
    [InlineData(1899)]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(ReferenceYear + 1)]
    [InlineData(2050)]
    public void InvalidManufactureYears_ManufactureYearAttribute_ReturnsValidationError(int year)
    {
        // Arrange
        ManufactureYearAttribute attribute = new();
        ValidationContext context = CreateValidationContext(year, "ManufactureYear");

        // Act
        ValidationResult? result = attribute.GetValidationResult(year, context);

        // Assert
        Assert.NotNull(result);
        Assert.Contains("ManufactureYear", result.MemberNames);
    }

    [Fact]
    public void NoTimeProviderInContext_ManufactureYearAttribute_FallsBackToSystemTimeProvider()
    {
        // Arrange
        ManufactureYearAttribute attribute = new();
        int currentSystemYear = TimeProvider.System.GetUtcNow().Year;
        ValidationContext context = new(currentSystemYear) { MemberName = "ManufactureYear" };

        // Act
        ValidationResult? validResult = attribute.GetValidationResult(currentSystemYear, context);
        ValidationResult? futureResult = attribute.GetValidationResult(currentSystemYear + 1, context);

        // Assert
        Assert.Equal(ValidationResult.Success, validResult);
        Assert.NotNull(futureResult);
        Assert.True(ManufactureYearAttribute.IsValidYear(currentSystemYear));
        Assert.False(ManufactureYearAttribute.IsValidYear(currentSystemYear + 1));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("2020")]
    public void NonIntegerValue_ManufactureYearAttribute_ReturnsValidationError(object? invalidValue)
    {
        // Arrange
        ManufactureYearAttribute attribute = new();
        ValidationContext context = CreateValidationContext(new object(), "ManufactureYear");

        // Act
        ValidationResult? result = attribute.GetValidationResult(invalidValue, context);

        // Assert
        Assert.NotNull(result);
        Assert.Contains("ManufactureYear", result.MemberNames);
    }

    [Theory]
    [InlineData(RepairCategory.Bodywork, "Karosszéria")]
    [InlineData(RepairCategory.Engine, "Motor")]
    [InlineData(RepairCategory.Suspension, "Futómű")]
    [InlineData(RepairCategory.Brakes, "Fékberendezés")]
    public void DefinedCategory_ToDisplayName_ReturnsExpectedHungarianLabel(
        RepairCategory category,
        string expectedLabel)
    {
        // Arrange
        RepairCategory value = category;

        // Act
        string label = value.ToDisplayName();

        // Assert
        Assert.Equal(expectedLabel, label);
    }

    [Fact]
    public void UndefinedCategory_ToDisplayName_ThrowsArgumentOutOfRangeException()
    {
        // Arrange
        RepairCategory invalidCategory = (RepairCategory)99;

        // Act
        Action act = () => _ = invalidCategory.ToDisplayName();

        // Assert
        Assert.Throws<ArgumentOutOfRangeException>(act);
    }

    [Theory]
    [InlineData(RepairStatus.Registered, "Felvett Munka")]
    [InlineData(RepairStatus.InProgress, "Elvégzés alatt")]
    [InlineData(RepairStatus.Completed, "Befejezett")]
    public void DefinedStatus_ToDisplayName_ReturnsExpectedHungarianLabel(
        RepairStatus status,
        string expectedLabel)
    {
        // Arrange
        RepairStatus value = status;

        // Act
        string label = value.ToDisplayName();

        // Assert
        Assert.Equal(expectedLabel, label);
    }

    [Fact]
    public void UndefinedStatus_ToDisplayName_ThrowsArgumentOutOfRangeException()
    {
        // Arrange
        RepairStatus invalidStatus = (RepairStatus)99;

        // Act
        Action act = () => _ = invalidStatus.ToDisplayName();

        // Assert
        Assert.Throws<ArgumentOutOfRangeException>(act);
    }

    [Theory]
    [InlineData(RepairStatus.Registered, RepairStatus.Registered, true)]
    [InlineData(RepairStatus.Registered, RepairStatus.InProgress, true)]
    [InlineData(RepairStatus.Registered, RepairStatus.Completed, true)]
    [InlineData(RepairStatus.InProgress, RepairStatus.InProgress, true)]
    [InlineData(RepairStatus.InProgress, RepairStatus.Completed, true)]
    [InlineData(RepairStatus.Completed, RepairStatus.Completed, true)]
    [InlineData(RepairStatus.InProgress, RepairStatus.Registered, false)]
    [InlineData(RepairStatus.Completed, RepairStatus.InProgress, false)]
    [InlineData(RepairStatus.Completed, RepairStatus.Registered, false)]
    [InlineData(RepairStatus.Registered, (RepairStatus)99, false)]
    [InlineData((RepairStatus)99, RepairStatus.Completed, false)]
    public void StatusTransitionMatrix_CanTransitionTo_EnforcesForwardOnlyWorkflow(
        RepairStatus current,
        RepairStatus target,
        bool expectedAllowed)
    {
        // Arrange
        RepairStatus fromStatus = current;

        // Act
        bool allowed = fromStatus.CanTransitionTo(target);

        // Assert
        Assert.Equal(expectedAllowed, allowed);
    }

    [Theory]
    [InlineData(RepairStatus.Registered, new[] { RepairStatus.Registered, RepairStatus.InProgress, RepairStatus.Completed })]
    [InlineData(RepairStatus.InProgress, new[] { RepairStatus.InProgress, RepairStatus.Completed })]
    [InlineData(RepairStatus.Completed, new[] { RepairStatus.Completed })]
    public void DefinedStatus_GetAllowedStatuses_ReturnsExpectedForwardStatuses(
        RepairStatus status,
        RepairStatus[] expectedAllowed)
    {
        // Arrange
        RepairStatus current = status;

        // Act
        IReadOnlyList<RepairStatus> allowed = current.GetAllowedStatuses();

        // Assert
        Assert.Equal(expectedAllowed, allowed);
    }

    [Fact]
    public void UndefinedStatus_GetAllowedStatuses_ThrowsArgumentOutOfRangeException()
    {
        // Arrange
        RepairStatus invalidStatus = (RepairStatus)99;

        // Act
        Action act = () => _ = invalidStatus.GetAllowedStatuses();

        // Assert
        Assert.Throws<ArgumentOutOfRangeException>(act);
    }

    [Theory]
    [InlineData(RepairStatus.Registered, true)]
    [InlineData(RepairStatus.InProgress, true)]
    [InlineData(RepairStatus.Completed, false)]
    [InlineData((RepairStatus)99, false)]
    public void RepairStatusValue_IsActive_ReturnsExpectedFlag(RepairStatus status, bool expectedActive)
    {
        // Arrange
        RepairStatus value = status;

        // Act
        bool isActive = value.IsActive();

        // Assert
        Assert.Equal(expectedActive, isActive);
    }

    [Fact]
    public void ValidCreateCustomerRequest_ValidateModel_Succeeds()
    {
        // Arrange
        CreateCustomerRequest request = new()
        {
            FullName = "Szabó Anna",
            Address = "4024 Debrecen, Piac u. 10.",
            Email = "szabo.anna@pelda.hu"
        };

        // Act
        (bool isValid, List<ValidationResult> results) = ValidateModel(request);

        // Assert
        Assert.True(isValid);
        Assert.Empty(results);
    }

    [Fact]
    public void EmptyEmailCreateCustomerRequest_ValidateModel_ReportsSingleErrorWithoutDuplicates()
    {
        // Arrange
        CreateCustomerRequest request = new()
        {
            FullName = "Szabó Anna",
            Address = "4024 Debrecen, Piac u. 10.",
            Email = "   "
        };

        // Act
        (bool isValid, List<ValidationResult> results) = ValidateModel(request);

        // Assert
        Assert.False(isValid);
        ValidationResult emailError = Assert.Single(results, r => r.MemberNames.Contains(nameof(CreateCustomerRequest.Email)));
        Assert.Equal("Az e-mail cím megadása kötelező.", emailError.ErrorMessage);
    }

    [Fact]
    public void WhitespaceAndInvalidEmailCreateCustomerRequest_ValidateModel_ReportsAllFieldErrors()
    {
        // Arrange
        CreateCustomerRequest request = new()
        {
            FullName = "   ",
            Address = "\t",
            Email = "rossz-email"
        };

        // Act
        (bool isValid, List<ValidationResult> results) = ValidateModel(request);

        // Assert
        Assert.False(isValid);
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(CreateCustomerRequest.FullName)));
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(CreateCustomerRequest.Address)));
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(CreateCustomerRequest.Email)));
    }

    [Fact]
    public void ValidUpdateCustomerRequest_ValidateModel_Succeeds()
    {
        // Arrange
        UpdateCustomerRequest request = new()
        {
            FullName = "Nagy Eszter",
            Address = "1051 Budapest, Sas u. 4.",
            Email = "nagy.eszter@pelda.hu"
        };

        // Act
        (bool isValid, List<ValidationResult> results) = ValidateModel(request);

        // Assert
        Assert.True(isValid);
        Assert.Empty(results);
    }

    [Fact]
    public void InvalidUpdateCustomerRequest_ValidateModel_ReportsAllFieldErrors()
    {
        // Arrange
        UpdateCustomerRequest request = new()
        {
            FullName = new string('A', 201),
            Address = "   ",
            Email = "nem-email"
        };

        // Act
        (bool isValid, List<ValidationResult> results) = ValidateModel(request);

        // Assert
        Assert.False(isValid);
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(UpdateCustomerRequest.FullName)));
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(UpdateCustomerRequest.Address)));
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(UpdateCustomerRequest.Email)));
    }

    [Theory]
    [InlineData("ABC-123")]
    [InlineData("AA BB-456")]
    public void ValidCreateRepairJobRequest_ValidateModel_Succeeds(string licensePlate)
    {
        // Arrange
        CreateRepairJobRequest request = new()
        {
            CustomerId = 1,
            LicensePlate = licensePlate,
            ManufactureYear = 2021,
            Category = RepairCategory.Engine,
            IssueDescription = "Motor olajcsere.",
            Severity = 5,
            RepairLog = null
        };

        // Act
        (bool isValid, List<ValidationResult> results) = ValidateModel(request);

        // Assert
        Assert.True(isValid);
        Assert.Empty(results);
    }

    [Fact]
    public void InvalidCreateRepairJobRequest_ValidateModel_ReportsAllPropertyErrors()
    {
        // Arrange
        CreateRepairJobRequest request = new()
        {
            CustomerId = 0,
            LicensePlate = "abc-123",
            ManufactureYear = ReferenceYear + 1,
            Category = (RepairCategory)99,
            IssueDescription = "   ",
            Severity = 11,
            RepairLog = new string('R', 2001)
        };

        // Act
        (bool isValid, List<ValidationResult> results) = ValidateModel(request);

        // Assert
        Assert.False(isValid);
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(CreateRepairJobRequest.CustomerId)));
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(CreateRepairJobRequest.LicensePlate)));
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(CreateRepairJobRequest.ManufactureYear)));
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(CreateRepairJobRequest.Category)));
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(CreateRepairJobRequest.IssueDescription)));
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(CreateRepairJobRequest.Severity)));
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(CreateRepairJobRequest.RepairLog)));
    }

    [Fact]
    public void EmptyPlateCreateRepairJobRequest_ValidateModel_ReportsSingleErrorWithoutDuplicates()
    {
        // Arrange
        CreateRepairJobRequest request = new()
        {
            CustomerId = 1,
            LicensePlate = "   ",
            ManufactureYear = 2020,
            Category = RepairCategory.Brakes,
            IssueDescription = "Fékbetét csere.",
            Severity = 5
        };

        // Act
        (bool isValid, List<ValidationResult> results) = ValidateModel(request);

        // Assert
        Assert.False(isValid);
        ValidationResult plateError = Assert.Single(results, r => r.MemberNames.Contains(nameof(CreateRepairJobRequest.LicensePlate)));
        Assert.Equal("A rendszám megadása kötelező.", plateError.ErrorMessage);
    }

    [Fact]
    public void InvalidAllPropertiesUpdateRepairJobRequest_ValidateModel_ReportsAllPropertyErrors()
    {
        // Arrange
        UpdateRepairJobRequest request = new()
        {
            CustomerId = 0,
            LicensePlate = "AA\tBB-123",
            ManufactureYear = 1850,
            Category = (RepairCategory)99,
            IssueDescription = "   ",
            Severity = 0,
            RepairLog = new string('L', 2001),
            Status = (RepairStatus)99
        };

        // Act
        (bool isValid, List<ValidationResult> results) = ValidateModel(request);

        // Assert
        Assert.False(isValid);
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(UpdateRepairJobRequest.CustomerId)));
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(UpdateRepairJobRequest.LicensePlate)));
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(UpdateRepairJobRequest.ManufactureYear)));
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(UpdateRepairJobRequest.Category)));
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(UpdateRepairJobRequest.IssueDescription)));
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(UpdateRepairJobRequest.Severity)));
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(UpdateRepairJobRequest.RepairLog)));
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(UpdateRepairJobRequest.Status)));
    }

    [Theory]
    [InlineData(RepairStatus.Registered, null)]
    [InlineData(RepairStatus.Registered, "")]
    [InlineData(RepairStatus.InProgress, null)]
    [InlineData(RepairStatus.InProgress, "   ")]
    public void NonCompletedUpdateRepairJobRequestWithoutLog_ValidateModel_Succeeds(
        RepairStatus status,
        string? repairLog)
    {
        // Arrange
        UpdateRepairJobRequest request = new()
        {
            CustomerId = 1,
            LicensePlate = "ABC-123",
            ManufactureYear = 2019,
            Category = RepairCategory.Brakes,
            IssueDescription = "Első fékbetét kopott.",
            Severity = 6,
            RepairLog = repairLog,
            Status = status
        };

        // Act
        (bool isValid, List<ValidationResult> results) = ValidateModel(request);

        // Assert
        Assert.True(isValid);
        Assert.Empty(results);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void CompletedUpdateRepairJobRequestWithoutLog_ValidateModel_FailsOnRepairLog(string? repairLog)
    {
        // Arrange
        UpdateRepairJobRequest request = new()
        {
            CustomerId = 1,
            LicensePlate = "ABC-123",
            ManufactureYear = 2019,
            Category = RepairCategory.Brakes,
            IssueDescription = "Első fékbetét kopott.",
            Severity = 6,
            RepairLog = repairLog,
            Status = RepairStatus.Completed
        };

        // Act
        (bool isValid, List<ValidationResult> results) = ValidateModel(request);

        // Assert
        Assert.False(isValid);
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(UpdateRepairJobRequest.RepairLog)));
    }

    [Fact]
    public void CompletedUpdateRepairJobRequestWithValidLog_ValidateModel_Succeeds()
    {
        // Arrange
        UpdateRepairJobRequest request = new()
        {
            CustomerId = 1,
            LicensePlate = "ABC-123",
            ManufactureYear = 2019,
            Category = RepairCategory.Brakes,
            IssueDescription = "Első fékbetét kopott.",
            Severity = 6,
            RepairLog = "Első fékbetétek és tárcsák kicserélve, fékpróba sikeres.",
            Status = RepairStatus.Completed
        };

        // Act
        (bool isValid, List<ValidationResult> results) = ValidateModel(request);

        // Assert
        Assert.True(isValid);
        Assert.Empty(results);
    }

    [Theory]
    [InlineData(RepairStatus.Registered)]
    [InlineData(RepairStatus.InProgress)]
    public void NonCompletedUpdateStatusRequestWithoutLog_ValidateModel_Succeeds(RepairStatus status)
    {
        // Arrange
        UpdateRepairJobStatusRequest request = new()
        {
            Status = status,
            RepairLog = null
        };

        // Act
        (bool isValid, List<ValidationResult> results) = ValidateModel(request);

        // Assert
        Assert.True(isValid);
        Assert.Empty(results);
    }

    [Fact]
    public void InvalidStatusAndTooLongLogUpdateStatusRequest_ValidateModel_ReportsBothErrors()
    {
        // Arrange
        UpdateRepairJobStatusRequest request = new()
        {
            Status = (RepairStatus)99,
            RepairLog = new string('N', 2001)
        };

        // Act
        (bool isValid, List<ValidationResult> results) = ValidateModel(request);

        // Assert
        Assert.False(isValid);
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(UpdateRepairJobStatusRequest.Status)));
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(UpdateRepairJobStatusRequest.RepairLog)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void CompletedUpdateStatusRequestWithoutLog_ValidateModel_FailsOnRepairLog(string? repairLog)
    {
        // Arrange
        UpdateRepairJobStatusRequest request = new()
        {
            Status = RepairStatus.Completed,
            RepairLog = repairLog
        };

        // Act
        (bool isValid, List<ValidationResult> results) = ValidateModel(request);

        // Assert
        Assert.False(isValid);
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(UpdateRepairJobStatusRequest.RepairLog)));
    }

    [Fact]
    public void CompletedUpdateStatusRequestWithLog_ValidateModel_Succeeds()
    {
        // Arrange
        UpdateRepairJobStatusRequest request = new()
        {
            Status = RepairStatus.Completed,
            RepairLog = "Futómű beállítva, próbaút rendben."
        };

        // Act
        (bool isValid, List<ValidationResult> results) = ValidateModel(request);

        // Assert
        Assert.True(isValid);
        Assert.Empty(results);
    }

    [Fact]
    public void OmittedCategoryJson_DeserializeCreateRepairJobRequest_ThrowsJsonException()
    {
        // Arrange
        const string json = """
            {
              "customerId": 1,
              "licensePlate": "ABC-123",
              "manufactureYear": 2020,
              "issueDescription": "Fékbetét kopott.",
              "severity": 5
            }
            """;

        // Act
        Action act = () => _ = JsonSerializer.Deserialize<CreateRepairJobRequest>(json, WebJsonOptions);

        // Assert
        Assert.Throws<JsonException>(act);
    }

    [Fact]
    public void OmittedStatusJson_DeserializeUpdateRepairJobStatusRequest_ThrowsJsonException()
    {
        // Arrange
        const string json = """
            {
              "repairLog": "Kész."
            }
            """;

        // Act
        Action act = () => _ = JsonSerializer.Deserialize<UpdateRepairJobStatusRequest>(json, WebJsonOptions);

        // Assert
        Assert.Throws<JsonException>(act);
    }

    private sealed class SingleServiceProvider(Type serviceType, object instance) : IServiceProvider
    {
        public object? GetService(Type requestedType) =>
            requestedType == serviceType ? instance : null;
    }
}
