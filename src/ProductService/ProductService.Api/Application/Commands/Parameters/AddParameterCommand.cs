using Shared.Contracts.Enums;

namespace ProductService.Api.Application.Commands.Parameters;

public sealed record AddParameterCommand(
    Guid ProductId,
    string Name,
    string Unit,
    DataType DataType
);

public sealed record AddParameterResult(Guid ProductId, Guid ParameterId);