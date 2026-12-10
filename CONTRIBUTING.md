# Contributing

Thanks for your interest in improving ClockMeter!

## Getting started

1. Fork the repository and clone your fork.
2. Install the .NET SDK for the target framework in `src/ClockMeter/ClockMeter.csproj`.
3. Build and run:
   ```powershell
   dotnet build
   dotnet run
   ```

## Making changes

- Create a branch from `main`: `git checkout -b feature/short-description`
- Keep changes focused; one feature or fix per pull request.
- Follow the existing code style (standard C# conventions, 4-space indentation).
- Make sure `dotnet build` passes with no warnings or errors.
- Manually verify: always-on-top, drag when unlocked, click-through when locked, resize, and that settings persist after restart. For network meter changes, also check both label positions, the labels/graph/date toggles, the font menus and the refresh rates (1, 3 and 5 seconds).
- Write clear commit messages describing what changed and why.

## Pull requests

- Describe the change and link related issues (for example `Fixes #12`).
- Include screenshots for visual changes.
- Be open to feedback; maintainers may request changes.

## Reporting bugs and requesting features

Use the [issue templates](https://github.com/bdshanto/Shan.ClockMeter/issues/new/choose). Include your Windows version, .NET version and steps to reproduce.

## Security

Do not open public issues for vulnerabilities. See [SECURITY.md](SECURITY.md).

## Code of Conduct

By participating, you agree to abide by the [Code of Conduct](CODE_OF_CONDUCT.md).

## License

By contributing, you agree that your contributions are licensed under the [MIT License](LICENSE).
