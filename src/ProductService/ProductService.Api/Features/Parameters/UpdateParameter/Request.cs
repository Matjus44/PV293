using Shared.Contracts.Enums;

namespace ProductService.Api.Features.Parameters.UpdateParameter;

public sealed record UpdateParameterRequest(string Name, string Unit, DataType DataType);
