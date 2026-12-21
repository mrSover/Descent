# Як викласти Descent: New Difficulties на GitHub і потрапити на tldmods.net

English version: [PUBLISH.en.md](PUBLISH.en.md). Технічні подробиці збірки: [docs/DEVELOPER.uk.md](docs/DEVELOPER.uk.md).

## 0. Яку збірку віддавати людям

Є дві збірки (див. `Descent.csproj`):

- `dotnet build -c Release` — **девелоперська**: усі логи, тестові клавіші F6/F7, налаштування «Хвилини / Дні» (за замовчуванням хвилини). Сама копіюється в папку `Mods` гри. **Гравцям не віддавати.**
- `dotnet build -c Beta` — **для людей** (бета-тест і реліз): без діагностичних логів і тестових клавіш, страждання й перепочинок завжди в днях, налаштування хвилин немає. Файл: `bin/Beta/Descent.dll`, у гру не копіюється.

Перед релізом: перевірити `Version` у `src/Mod.cs` і хоч раз запустити бета-DLL у грі (поклавши її в `Mods` замість девелоперської).

## 1. Акаунт і репозиторій

1. Зареєструйся на https://github.com (якщо ще немає акаунта).
2. Справа вгорі **+ → New repository**.
   - Repository name: `Descent`.
   - **Public** — інакше сайт модів не зможе брати звідти файл.
   - Галочки README / .gitignore / license **не ставити** (файли вже є тут або додамо нижче).
3. Натисни **Create repository**. GitHub покаже адресу виду `https://github.com/<твій-логін>/Descent.git`.

## 2. Ліцензія

Вже обрано: **MIT**, файл `LICENSE` (Copyright (c) 2026 Sover).

## 3. Завантажити код

Що потрапляє в репозиторій: `src/`, `data/`, `docs/`, `Descent.csproj`, `INSTALL.md`, `INSTALL.en.md`, `PUBLISH.md`, `PUBLISH.en.md`, `README.md`, `LICENSE`, `.gitignore`.
**Не** потрапляють: `bin/`, `obj/` (результати збірки) — для цього файл `.gitignore`.
`README.md` і `.gitignore` ще не створені — попроси Claude зробити їх перед першим завантаженням.

Найпростіше — попросити Claude виконати команди нижче. Вручну (Git Bash у папці `Descent`):

```
git init -b main
git add src data docs Descent.csproj INSTALL.md INSTALL.en.md PUBLISH.md PUBLISH.en.md README.md LICENSE .gitignore
git commit -m "Descent 0.2.0"
git remote add origin https://github.com/<твій-логін>/Descent.git
git push -u origin main
```

Під час першого `git push` відкриється вікно входу в GitHub — увійди у свій акаунт.

## 4. Реліз (саме звідси гравці і сайт беруть DLL)

1. Зібрати мод для людей: `dotnet build -c Beta` → файл `bin/Beta/Descent.dll`.
2. На сторінці репозиторію: **Releases → Draft a new release**.
3. **Choose a tag** → впиши `v0.2.0` → *Create new tag*.
4. Title: `Descent 0.2.0`. В описі — що змінилось (для першого релізу: короткий опис мода + посилання на INSTALL.md).
5. Перетягни `Descent.dll` у поле **Attach binaries**.
6. **Publish release**.

Пряме посилання на останню версію тоді буде:
`https://github.com/<твій-логін>/Descent/releases/latest/download/Descent.dll`

## 5. Потрапити на tldmods.net

Сайт — каталог: кожен мод там посилається на GitHub-репозиторій автора, а версію і файл бере з релізів автоматично.
Форми подачі на сайті немає — пиши в Discord спільноти моддингу TLD: https://discord.gg/EhBWKRx

Що вказати в повідомленні:
- назва мода і посилання на репозиторій;
- коротко, що робить (2–3 речення);
- залежності: **ModSettings**, **ModData**;
- версія гри: **2.61**, MelonLoader **0.7.2**;
- що він конфліктує з **MiseryModePlus** (обидва змінюють «Страждання»).

## 6. Наступні версії

1. Змінити `Version` у `src/Mod.cs` (наприклад, `0.2.1` — виправлення, `0.3.0` — нові можливості, `1.0.0` — перша стабільна).
2. `git add -A && git commit -m "0.2.1: що змінено" && git push`
3. `dotnet build -c Beta` і новий реліз із тегом `v0.2.1` і новим `bin/Beta/Descent.dll` (крок 4). Сайт підхопить його сам.
