TASK: T46
STATUS: DONE
SUMMARY: The UC-02 Update User Profile application layer (command, result, handler) is written in Applications/Mahyar.Application/Identity/Uc02UpdateProfile/ with the exact declarations from the brief. The handler builds DisplayName, loads the user, calls User.UpdateProfile, saves once, and returns the new profile values; a missing user throws NotFoundException identity.user_not_found.
VALIDATION: cd /home/claude/mahyarapp && d=Applications/Mahyar.Application/Identity/Uc02UpdateProfile; grep ... (five greps on $d files); echo "exit=$?" -> exit=0
CHECKS:
- the three files exist with the exact type declarations in INTERFACES - pass (verified by grep in validation)
- the handler uses only IUserRepository.GetByIdAsync, User.UpdateProfile and IUnitOfWork.SaveChangesAsync - pass (handler also calls DisplayName.Create as step (a), as the brief requires)
- missing user throws NotFoundException with code identity.user_not_found - pass (handler line throws with that code and message)
- not built: no .NET SDK in this environment; CI compiles it
FLAGS: none
QUESTIONS: none
SUSPECT: none
FILES:
- Applications/Mahyar.Application/Identity/Uc02UpdateProfile/Uc02UpdateProfileCommand.cs (new)
- Applications/Mahyar.Application/Identity/Uc02UpdateProfile/Uc02UpdateProfileResult.cs (new)
- Applications/Mahyar.Application/Identity/Uc02UpdateProfile/Uc02UpdateProfileHandler.cs (new)
- handover/orchestrator/outputs/T46/return.md (new)
