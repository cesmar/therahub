using TheraHub.Application.Abstractions.Mediator;
using TheraHub.Application.Abstractions.Results;

namespace TheraHub.Application.Practices;

public sealed record RenamePracticeCommand(string Name) : ICommand<Unit>;
