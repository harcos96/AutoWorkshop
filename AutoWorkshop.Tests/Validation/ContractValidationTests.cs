using System.ComponentModel.DataAnnotations;
using AutoWorkshop.Contracts.Customers;
using AutoWorkshop.Contracts.Enums;
using AutoWorkshop.Contracts.RepairJobs;
using AutoWorkshop.Contracts.Validation;
using AutoWorkshop.Tests.TestDoubles;

namespace AutoWorkshop.Tests.Validation;

public sealed class ContractValidationTests
{
    private const int ReferenceYear = 2026;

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
    [InlineData("AA\nBB-123")]
    [InlineData("  ZZ\tYY-000  ")]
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

    [Theory]
    [InlineData(RepairCategory.Bodywork, "Karosszéria")]
    [InlineData(RepairCategory.Engine, "Motor")]
    [InlineData(RepairCategory.Suspension, "Futómű")]
    [InlineData(RepairCategory.Brakes, "Fékberendezés")]
    public void RepairCategory_ToDisplayName_ReturnsExpectedHungarianLabel(
        RepairCategory category,
        string expectedLabel)
    {
        // Act
        string label = category.ToDisplayName();

        // Assert
        Assert.Equal(expectedLabel, label);
    }

    [Theory]
    [InlineData(RepairStatus.Registered, "Felvett Munka")]
    [InlineData(RepairStatus.InProgress, "Elvégzés alatt")]
    [InlineData(RepairStatus.Completed, "Befejezett")]
    public void RepairStatus_ToDisplayName_ReturnsExpectedHungarianLabel(
        RepairStatus status,
        string expectedLabel)
    {
        // Act
        string label = status.ToDisplayName();

        // Assert
        Assert.Equal(expectedLabel, label);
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
    public void StatusTransitionMatrix_CanTransitionTo_EnforcesForwardOnlyWorkflow(
        RepairStatus current,
        RepairStatus target,
        bool expectedAllowed)
    {
        // Act
        bool allowed = current.CanTransitionTo(target);

        // Assert
        Assert.Equal(expectedAllowed, allowed);
    }

    [Fact]
    public void EachStatus_GetAllowedStatusesAndIsActive_ReturnsExpectedValues()
    {
        // Act & Assert
        Assert.Equal(
            [RepairStatus.Registered, RepairStatus.InProgress, RepairStatus.Completed],
            RepairStatus.Registered.GetAllowedStatuses());
        Assert.Equal(
            [RepairStatus.InProgress, RepairStatus.Completed],
            RepairStatus.InProgress.GetAllowedStatuses());
        Assert.Equal(
            [RepairStatus.Completed],
            RepairStatus.Completed.GetAllowedStatuses());

        Assert.True(RepairStatus.Registered.IsActive());
        Assert.True(RepairStatus.InProgress.IsActive());
        Assert.False(RepairStatus.Completed.IsActive());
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

    private sealed class SingleServiceProvider(Type serviceType, object instance) : IServiceProvider
    {
        public object? GetService(Type requestedType) =>
            requestedType == serviceType ? instance : null;
    }
}
