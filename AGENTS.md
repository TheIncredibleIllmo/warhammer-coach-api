# warhammer-coach-api

.NET 10 back end of Road to 1000, a coach for new Warhammer 40,000 players. Commands: `README.md`. Design: [docs/backend-design.md](https://github.com/TheIncredibleIllmo/warhammer-coach/blob/main/docs/backend-design.md).

## Always
- This repo is public. Never add rules text, datasheets, photos, PDFs or Games Workshop art.
- Work in the shared folder: clone [warhammer-coach](https://github.com/TheIncredibleIllmo/warhammer-coach) and run `tools/setup.sh`. It holds the skills, the hooks, the design documents and the other repos.
- At most 3 parameters per function. Simple and readable beats clever.
- Handlers return `Result<T>`. Expected problems are errors in it, never exceptions, and one place turns them into HTTP.
- Everything the player reads exists in English and Spanish (Latin America): `T("...", "...")`.
- Minimal APIs, vertical slices, FluentValidation, EF Core 10 on PostgreSQL. No MediatR, AutoMapper or generic repository.
- Answers shown to the player are computed or checked in code.

## Pull requests
- `main` only changes through a pull request, and never push without the owner's yes.
- Auto-merge is on by default. It waits for the pipeline `warhammer-coach-api-cd`, for Copilot's review of the newest commit, and for every conversation to be resolved.
- Fix every high and medium finding before you resolve its conversation. Only resolve one without a change when it is wrong, and say why. Answer low ones too: fix, or say why not.

## Code Review Rules
Report these as P1:
- Rules text, datasheets, photos, PDFs, Games Workshop art, secrets or personal data: the repo is public.
- Behaviour that changed without a test that would fail without it.
- An expected problem thrown as an exception instead of a `Result<T>`.
