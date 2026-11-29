# Giving playground

A small .NET 8+ playground for trying Claude Code in GitHub Actions.
It holds a fee calculator for church giving, with xUnit tests.

## Solution
- `Giving/` – the code (class library)
- `Giving.Tests/` – xUnit tests
- Build: `dotnet build` · Test: `dotnet test`

## Rules
1. Money is always `decimal`, never `double` or `float`. Round to cents only at the end, using `MidpointRounding.AwayFromZero`.
2. Every business rule gets an xUnit test, including edge cases (zero, very small gifts, very large gifts).
3. A task is only done when `dotnet build` and `dotnet test` both pass.
4. Keep changes small; explain the reasoning in the pull request description.
5. Never commit secrets, API keys or personal data.
6. If a requirement is unclear, ask in the issue or pull request instead of guessing.