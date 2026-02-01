using Shared.Contracts.Enums;

namespace ProductService.Api.Features.Parameters.AddParameter;

public sealed record AddParameterRequest(string Name, string Unit, DataType DataType);
