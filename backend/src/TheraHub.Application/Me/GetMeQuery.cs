using TheraHub.Application.Abstractions.Mediator;

namespace TheraHub.Application.Me;

public sealed record GetMeQuery : IQuery<MeResponse>;
