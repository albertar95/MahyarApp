TASK: T47
STATUS: DONE
SUMMARY: The UC-03 Update User Preferences application layer (command, result, handler) is written in Applications/Mahyar.Application/Identity/Uc03UpdatePreferences/ with the exact declarations from the brief. The handler builds the language, parses the theme case-insensitively with Enum.IsDefined (unknown values throw identity.invalid_theme), loads the user, updates preferences, saves once, and throws identity.user_not_found when the user is missing.
VALIDATION: cd /home/claude/mahyarapp && d=Applications/Mahyar.Application/Identity/Uc03UpdatePreferences; grep ... (five greps on $d files); echo "exit=$?" -> exit=0
CHECKS:
- the three files exist with the exact declarations in INTERFACES - pass (verified by grep in validation)
- theme parsing is case-insensitive and rejects undefined values with identity.invalid_theme - pass (Enum.TryParse ignoreCase plus Enum.IsDefined, else ValidationException)
- missing user throws identity.user_not_found - pass (NotFoundException with that code)
- Result.Language is the Language.Code and Result.Theme is the enum name - pass (Theme.ToString())
- not built: no .NET SDK in this environment; CI compiles it
FLAGS: none
QUESTIONS: none
SUSPECT: none
FILES:
- Applications/Mahyar.Application/Identity/Uc03UpdatePreferences/Uc03UpdatePreferencesCommand.cs (new)
- Applications/Mahyar.Application/Identity/Uc03UpdatePreferences/Uc03UpdatePreferencesResult.cs (new)
- Applications/Mahyar.Application/Identity/Uc03UpdatePreferences/Uc03UpdatePreferencesHandler.cs (new)
- handover/orchestrator/outputs/T47/return.md (new)
