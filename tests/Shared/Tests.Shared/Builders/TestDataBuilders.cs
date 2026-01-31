using Bogus;
using Shared.Contracts.Enums;
using Shared.Contracts.Events;

namespace Tests.Shared.Builders;

/// <summary>
/// Provides fluent builders for creating test data using Bogus.
/// </summary>
public static class TestDataBuilders
{
    private static readonly Faker Faker = new();

    #region Product Events

    public static ProductCreatedBuilder ProductCreated() => new();

    public class ProductCreatedBuilder
    {
        private Guid _productId = Guid.NewGuid();
        private string _name = Faker.Commerce.ProductName();
        private string _code = Faker.Random.AlphaNumeric(10).ToUpper();
        private string? _description = Faker.Commerce.ProductDescription();

        public ProductCreatedBuilder WithProductId(Guid productId) { _productId = productId; return this; }
        public ProductCreatedBuilder WithName(string name) { _name = name; return this; }
        public ProductCreatedBuilder WithCode(string code) { _code = code; return this; }
        public ProductCreatedBuilder WithDescription(string? description) { _description = description; return this; }

        public ProductCreated Build() => new()
        {
            ProductId = _productId,
            Name = _name,
            Code = _code,
            Description = _description
        };
    }

    public static QualityRuleCreatedBuilder QualityRuleCreated() => new();

    public class QualityRuleCreatedBuilder
    {
        private Guid _productId = Guid.NewGuid();
        private Guid _parameterId = Guid.NewGuid();
        private Guid _ruleVersionId = Guid.NewGuid();
        private int _version = 1;
        private RuleType _ruleType = RuleType.Range;
        private decimal? _minValue = 0m;
        private decimal? _maxValue = 100m;
        private decimal? _expectedValue;
        private decimal? _tolerance;
        private string[]? _allowedValues;

        public QualityRuleCreatedBuilder WithProductId(Guid productId) { _productId = productId; return this; }
        public QualityRuleCreatedBuilder WithParameterId(Guid parameterId) { _parameterId = parameterId; return this; }
        public QualityRuleCreatedBuilder WithRuleVersionId(Guid ruleVersionId) { _ruleVersionId = ruleVersionId; return this; }
        public QualityRuleCreatedBuilder WithVersion(int version) { _version = version; return this; }
        public QualityRuleCreatedBuilder WithRuleType(RuleType ruleType) { _ruleType = ruleType; return this; }
        public QualityRuleCreatedBuilder WithRange(decimal min, decimal max)
        {
            _ruleType = RuleType.Range;
            _minValue = min;
            _maxValue = max;
            return this;
        }
        public QualityRuleCreatedBuilder WithExactValue(decimal expected)
        {
            _ruleType = RuleType.Exact;
            _expectedValue = expected;
            return this;
        }
        public QualityRuleCreatedBuilder WithTolerance(decimal expected, decimal tolerance)
        {
            _ruleType = RuleType.Tolerance;
            _expectedValue = expected;
            _tolerance = tolerance;
            return this;
        }
        public QualityRuleCreatedBuilder WithMinimum(decimal min)
        {
            _ruleType = RuleType.Minimum;
            _minValue = min;
            return this;
        }
        public QualityRuleCreatedBuilder WithMaximum(decimal max)
        {
            _ruleType = RuleType.Maximum;
            _maxValue = max;
            return this;
        }
        public QualityRuleCreatedBuilder WithAllowedValues(params string[] values)
        {
            _ruleType = RuleType.Exact;
            _allowedValues = values;
            return this;
        }

        public QualityRuleCreated Build() => new()
        {
            ProductId = _productId,
            ParameterId = _parameterId,
            RuleVersionId = _ruleVersionId,
            Version = _version,
            RuleType = _ruleType,
            MinValue = _minValue,
            MaxValue = _maxValue,
            ExpectedValue = _expectedValue,
            Tolerance = _tolerance,
            AllowedValues = _allowedValues
        };
    }

    #endregion

    #region Equipment Events

    public static EquipmentRegisteredBuilder EquipmentRegistered() => new();

    public class EquipmentRegisteredBuilder
    {
        private Guid _equipmentId = Guid.NewGuid();
        private string _identifier = $"EQ-{Faker.Random.Number(1000, 9999)}";
        private string _name = Faker.Commerce.ProductName();
        private EquipmentType _type = Faker.PickRandom<EquipmentType>();
        private string? _location = Faker.Address.BuildingNumber();
        private EquipmentStatus _status = EquipmentStatus.Operational;

        public EquipmentRegisteredBuilder WithEquipmentId(Guid equipmentId) { _equipmentId = equipmentId; return this; }
        public EquipmentRegisteredBuilder WithIdentifier(string identifier) { _identifier = identifier; return this; }
        public EquipmentRegisteredBuilder WithName(string name) { _name = name; return this; }
        public EquipmentRegisteredBuilder WithType(EquipmentType type) { _type = type; return this; }
        public EquipmentRegisteredBuilder WithLocation(string? location) { _location = location; return this; }
        public EquipmentRegisteredBuilder WithStatus(EquipmentStatus status) { _status = status; return this; }

        public EquipmentRegistered Build() => new()
        {
            EquipmentId = _equipmentId,
            Identifier = _identifier,
            Name = _name,
            Type = _type,
            Location = _location,
            Status = _status
        };
    }

    public static EquipmentStatusChangedBuilder EquipmentStatusChanged() => new();

    public class EquipmentStatusChangedBuilder
    {
        private Guid _equipmentId = Guid.NewGuid();
        private string _identifier = $"EQ-{Faker.Random.Number(1000, 9999)}";
        private EquipmentStatus _status = EquipmentStatus.Operational;
        private DateTime? _calibrationValidUntil;

        public EquipmentStatusChangedBuilder WithEquipmentId(Guid equipmentId) { _equipmentId = equipmentId; return this; }
        public EquipmentStatusChangedBuilder WithIdentifier(string identifier) { _identifier = identifier; return this; }
        public EquipmentStatusChangedBuilder WithStatus(EquipmentStatus status) { _status = status; return this; }
        public EquipmentStatusChangedBuilder WithCalibrationValidUntil(DateTime? validUntil) { _calibrationValidUntil = validUntil; return this; }

        public EquipmentStatusChanged Build() => new()
        {
            EquipmentId = _equipmentId,
            Identifier = _identifier,
            Status = _status,
            CalibrationValidUntil = _calibrationValidUntil
        };
    }

    #endregion

    #region Inspection Events

    public static InspectionFailedBuilder InspectionFailed() => new();

    public class InspectionFailedBuilder
    {
        private Guid _inspectionId = Guid.NewGuid();
        private Guid _productId = Guid.NewGuid();
        private Guid? _equipmentId = Guid.NewGuid();
        private FailedMeasurement[] _failedMeasurements = Array.Empty<FailedMeasurement>();

        public InspectionFailedBuilder WithInspectionId(Guid inspectionId) { _inspectionId = inspectionId; return this; }
        public InspectionFailedBuilder WithProductId(Guid productId) { _productId = productId; return this; }
        public InspectionFailedBuilder WithEquipmentId(Guid? equipmentId) { _equipmentId = equipmentId; return this; }
        public InspectionFailedBuilder WithFailedMeasurements(params FailedMeasurement[] measurements)
        {
            _failedMeasurements = measurements;
            return this;
        }
        public InspectionFailedBuilder WithFailedMeasurementCount(int count)
        {
            _failedMeasurements = Enumerable.Range(0, count)
                .Select(_ => new FailedMeasurement
                {
                    ParameterId = Guid.NewGuid(),
                    ParameterName = Faker.Lorem.Word(),
                    MeasuredValue = Faker.Random.Decimal(0, 100).ToString("F2"),
                    ExpectedValue = "50.00",
                    DeviationNote = "Out of range"
                })
                .ToArray();
            return this;
        }

        public InspectionFailed Build() => new()
        {
            InspectionId = _inspectionId,
            ProductId = _productId,
            EquipmentId = _equipmentId,
            FailedMeasurements = _failedMeasurements
        };
    }

    public static InspectionPassedBuilder InspectionPassed() => new();

    public class InspectionPassedBuilder
    {
        private Guid _inspectionId = Guid.NewGuid();
        private Guid _productId = Guid.NewGuid();
        private Guid? _equipmentId = Guid.NewGuid();

        public InspectionPassedBuilder WithInspectionId(Guid inspectionId) { _inspectionId = inspectionId; return this; }
        public InspectionPassedBuilder WithProductId(Guid productId) { _productId = productId; return this; }
        public InspectionPassedBuilder WithEquipmentId(Guid? equipmentId) { _equipmentId = equipmentId; return this; }

        public InspectionPassed Build() => new()
        {
            InspectionId = _inspectionId,
            ProductId = _productId,
            EquipmentId = _equipmentId
        };
    }

    #endregion

    #region NCR Events

    public static NcrCreatedBuilder NcrCreated() => new();

    public class NcrCreatedBuilder
    {
        private Guid _ncrId = Guid.NewGuid();
        private Guid _inspectionId = Guid.NewGuid();
        private Guid _productId = Guid.NewGuid();

        public NcrCreatedBuilder WithNcrId(Guid ncrId) { _ncrId = ncrId; return this; }
        public NcrCreatedBuilder WithInspectionId(Guid inspectionId) { _inspectionId = inspectionId; return this; }
        public NcrCreatedBuilder WithProductId(Guid productId) { _productId = productId; return this; }

        public NcrCreated Build() => new()
        {
            NcrId = _ncrId,
            InspectionId = _inspectionId,
            ProductId = _productId
        };
    }

    #endregion
}
