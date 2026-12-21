# Publishing Descent: New Difficulties on GitHub and tldmods.net

Українська версія: [PUBLISH.md](PUBLISH.md). Build details: [docs/DEVELOPER.md](docs/DEVELOPER.md).

## 0. Which build goes to players

There are two builds (see `Descent.csproj`):

- `dotnet build -c Release` — **developer build**: all logs, test keys F6/F7, the "Minutes / Days" setting (Minutes by default). Auto-copied to the game's `Mods` folder. **Never give this one to players.**
- `dotnet build -c Beta` — **for people** (beta test and release): no diagnostic logs, no test keys, afflictions and respite always in days, no minutes setting. Output `bin/Beta/Descent.dll`, not copied to the game.

Before a release: check `Version` in `src/Mod.cs`, and run the beta DLL in the game at least once (put it into `Mods` instead of the developer one).

## 1. Account and repository

1. Sign up at https://github.com if needed.
2. Top right **+ → New repository**.
   - Repository name: `Descent`.
   - **Public** — otherwise the mod site cannot fetch the file.
   - Do **not** tick README / .gitignore / license (the files exist here or are added below).
3. **Create repository**. GitHub shows an address like `https://github.com/<your-login>/Descent.git`.

## 2. License

Already chosen: **MIT**, file `LICENSE` (Copyright (c) 2026 Sover).

## 3. Upload the code

Goes into the repository: `src/`, `data/`, `docs/`, `Descent.csproj`, `INSTALL.md`, `INSTALL.en.md`, `PUBLISH.md`, `PUBLISH.en.md`, `README.md`, `LICENSE`, `.gitignore`.
Does **not**: `bin/`, `obj/` (build output) — that is what `.gitignore` is for.
`README.md` and `.gitignore` do not exist yet — create them before the first upload.

In Git Bash inside the `Descent` folder:

```
git init -b main
git add src data docs Descent.csproj INSTALL.md INSTALL.en.md PUBLISH.md PUBLISH.en.md README.md LICENSE .gitignore
git commit -m "Descent 0.2.0"
git remote add origin https://github.com/<your-login>/Descent.git
git push -u origin main
```

The first `git push` opens a GitHub sign-in window.

## 4. Release (players and the site download the DLL from here)

1. Build for people: `dotnet build -c Beta` → `bin/Beta/Descent.dll`.
2. On the repository page: **Releases → Draft a new release**.
3. **Choose a tag** → `v0.2.0` → *Create new tag*.
4. Title: `Descent 0.2.0`. Description: what changed (first release: short mod description + link to INSTALL.en.md).
5. Drag `Descent.dll` into **Attach binaries**.
6. **Publish release**.

Direct link to the latest version:
`https://github.com/<your-login>/Descent/releases/latest/download/Descent.dll`

## 5. Getting listed on tldmods.net

The site is a catalogue: each mod points to the author's GitHub repository, and versions and files are taken from its releases automatically.
There is no submission form — post in the TLD modding Discord: https://discord.gg/EhBWKRx

Include:
- mod name and repository link;
- what it does (2–3 sentences);
- dependencies: **ModSettings**, **ModData**;
- game version **2.61**, MelonLoader **0.7.2**;
- conflicts with **MiseryModePlus** (both change Misery).

## 6. Next versions

1. Change `Version` in `src/Mod.cs` (`0.2.1` fixes, `0.3.0` features, `1.0.0` first stable).
2. `git add -A && git commit -m "0.2.1: what changed" && git push`
3. `dotnet build -c Beta`, then a new release tagged `v0.2.1` with the new `bin/Beta/Descent.dll` (step 4). The site picks it up by itself.
