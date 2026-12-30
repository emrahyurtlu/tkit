# tkit

[![ci](https://github.com/emrahyurtlu/tkit/actions/workflows/ci.yml/badge.svg)](https://github.com/emrahyurtlu/tkit/actions/workflows/ci.yml)

A small .NET command-line tool for teams that run many services. It does two things:

- `tkit new service` creates an ASP.NET Core service that is ready for containers and Kubernetes.
- `tkit check` tells you whether a service, new or old, still follows the team's standards.

A template alone only helps on the first day. The check keeps services consistent after that, on a laptop or in a pipeline.

## Install

Requires the .NET 10 SDK. The package is not on NuGet, so build it from source:

```bash
git clone https://github.com/emrahyurtlu/tkit && cd tkit
dotnet pack src/TKit -c Release
dotnet tool install --global EmrahYurtlu.TKit --source ./artifacts
```

## Create a service

```bash
tkit new service LoanApplication --output ./services
```

The service comes with:

- JSON logs and a correlation id that appears in logs, error responses and the response header
- separate liveness and readiness endpoints
- RFC 9457 problem details for errors
- a non-root container image with no shell
- a Kubernetes manifest and a GitHub Actions workflow

It has no NuGet dependencies. Use `--dry-run` to list the files without writing them.

## Check a service

```bash
tkit check ./services/LoanApplication
```

| Rule | Standard |
|---|---|
| TK001 | Service has a Dockerfile |
| TK002 | Container does not run as root |
| TK003 | Base images have a fixed version |
| TK004 | Liveness and readiness endpoints are separate |
| TK005 | Nullable is on and warnings fail the build |
| TK006 | No secrets in appsettings files |
| TK007 | Kubernetes deployments define probes and resources |

Skip a rule with `--disable TK007`. Use `--format json` to read the result from another tool.

| Exit code | Meaning |
|---|---|
| 0 | Success |
| 1 | The service breaks a rule |
| 2 | The tool was called wrongly or could not read or write files |

## Limits

- The checks read text; they do not compile the service. TK004, for example, looks for the endpoint paths in C# files.
- TK007 checks each Deployment as a whole, not each container in it.
- TK006 finds common secret names. It does not replace a secret scanner.

## Design decisions

- [ADR 1: Generate the shared code instead of shipping a package](docs/adr/0001-generate-shared-code.md)
- [ADR 2: Exit codes separate violations from wrong usage](docs/adr/0002-exit-codes.md)

## Add a rule

Implement `IRule`, add it to `RuleCatalog`, and write a test for a passing and a failing case.
The test `A_new_service_passes_every_check` fails if the template does not follow the new rule.
