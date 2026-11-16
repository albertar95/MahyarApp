TASK: T51
STATUS: DONE
SUMMARY: CommonPasswordValidator and the csproj embedded resource are written as briefed. Per orchestrator decision D48 (option B) it is registered with services.AddScoped<IPasswordValidator<MahyarAccount>>(_ => new CommonPasswordValidator()) after the AddIdentityCore chain, so DI uses the parameterless constructor.
VALIDATION: (T51 command with the D48 grep for "_ => new CommonPasswordValidator()", run from /home/claude/mahyarapp) exit=0
CHECKS:
 - class, constants and signatures exactly as INTERFACES: pass - both ctors, ValidateAsync, ErrorCode, static Lazy<HashSet<string>> cache, OrdinalIgnoreCase, trimmed compare, missing resource -> InvalidOperationException with the given text.
 - csproj embeds the list with the LogicalName; DI registers the validator by factory; no other lines changed: pass - git diff shows 0 deleted lines; DependencyInjection.cs +2 added lines (registration and a blank line). Not compiled (no SDK).
FLAGS: none
QUESTIONS: none (Q1 answered by D48, option B)
SUSPECT: none
FILES: Infrastructure/Mahyar.Infrastructure/Identity/CommonPasswordValidator.cs (new, no BOM); Infrastructure/Mahyar.Infrastructure/Mahyar.Infrastructure.csproj (+4 lines); Infrastructure/Mahyar.Infrastructure/DependencyInjection.cs (+2 lines); handover/orchestrator/outputs/T51/return.md
