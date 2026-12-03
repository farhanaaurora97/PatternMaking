# Project wrap-up — “all done” checklist

Use this once before you call the PatternPro pilot **finished** and hand off to the factory team.

## A. Ship package (required)

- [ ] **Close PatternPro.Desktop** (no file locks).
- [ ] **C: drive** has at least **5 GB** free (clear `%TEMP%` if needed).
- [ ] Build or refresh team output:

```powershell
cd E:\Code\PatternMaking
powershell -ExecutionPolicy Bypass -File tools\repack-team-zip.ps1
```

If Release build is missing or outdated, use full publish when disk allows:

```powershell
powershell -ExecutionPolicy Bypass -File tools\publish-team-package.ps1 -SkipLaunchTest
```

- [ ] **Verify** (must pass before sharing):

```powershell
Get-Content dist\PatternPro-Desktop-win-x64\appsettings.Team.json
```

Expect: `Host=192.168.x.x` (your LAN IP), **not** `localhost`, **not** `Password=1234`, **no** `Admin@123`.

- [ ] Confirm ZIP exists: `dist\PatternPro-Desktop-1.0-win-x64.zip`
- [ ] Confirm **no** `appsettings.Development.json` inside the ZIP folder.

## B. Security & credentials (required)

- [ ] Passwords live in `dist\delivery-credentials-*.txt` only — **not** in the ZIP, **not** in git.
- [ ] Each designer got **their own** username/password (avoid shared admin for daily work).
- [ ] PostgreSQL on **PC 1** uses a **strong** password (same as in team appsettings).

## C. Quality (required)

- [ ] Automated:

```powershell
dotnet test PatternPro.Tests\PatternPro.Tests.csproj
powershell -ExecutionPolicy Bypass -File tools\qa-desktop-delivery-checklist.ps1
```

- [ ] **Manual once** on Release or extracted ZIP: logout/login, Library, Refresh, Canvas (M → Generate), Export → Downloads, Admin modal centered.

## D. Customer simulation (strongly recommended)

- [ ] **Second PC or VM**: extract ZIP only → login → Refresh → Canvas → Export once.
- [ ] Console or logs show **PostgreSQL team server**, not “local JSON”.

## E. Handover (required)

Send together:

1. `PatternPro-Desktop-1.0-win-x64.zip`
2. `dist\HANDOVER_SEND_WITH_ZIP.txt` (or copy inside ZIP)
3. `docs\MULTI_PC_SETUP.md` (optional full guide)
4. Per-user passwords (secure channel)

## F. Version record (recommended)

After ZIP is verified:

```powershell
git add -A
git commit -m "PatternPro Desktop 1.0 team pilot ready for factory handoff"
git tag -a desktop-1.0 -m "Matches PatternPro-Desktop-1.0-win-x64.zip"
git push origin HEAD --tags
```

Skip git steps if your team does not use tags; keep a note of **date + ZIP filename** instead.

## G. After handoff (ops)

- **PC 1** stays on with PostgreSQL **5433** during working hours.
- **IP change** → re-run `publish-team-package.ps1` / `repack-team-zip.ps1` → new ZIP.
- See `docs\AFTER_DELIVERY.md` for rotation and health checks.

---

## Definition of “all done”

You are **done** when:

1. Verified team **ZIP** is shared.
2. At least **one non-dev PC** ran the app against **PC 1 Postgres**.
3. Credentials and handover doc are with the **admin / manager**.
4. You have a **tag or written version** matching the ZIP name.

Everything else (Cypress screenshots, future features) is **outside** this pilot wrap-up.
