# Free React + ASP.NET Core + SQL Server Starter Template

A free React + ASP.NET Core + SQL Server starter template and boilerplate for building websites or web apps with an AI coding agent. The starter project separates app wiring, core capabilities and optional features. A skeleton, not a finished product: no theme, content or optional features are included.

[Free React + ASP.NET Core + SQL Server starter template: details and setup](https://codigoai.dev/library/stacks/react-dotnet-sqlserver).

Related: [React + ASP.NET Core + Azure SQL](https://github.com/codigoai-dev/starter-project-react-dotnet-azure) · [Angular + ASP.NET Core + SQL Server](https://github.com/codigoai-dev/starter-project-angular-dotnet-sqlserver) · [React + Spring Boot](https://github.com/codigoai-dev/starter-project-react-springboot-postgres) · [All starter templates](https://codigoai.dev/library/stacks).

It keeps code in the right place. It doesn't check that the code works or is secure, so review what gets built.

**Stack:** React (TypeScript), ASP.NET Core (C#), SQL Server. No UI library or ORM.

**Build tool:** Vite comes set up for the React frontend. You can replace it; `core/` and `features/` stay where they are.

**Search engines:** fixed public pages are built into real HTML. Pages showing database content get a proper title and description, but their content loads in the browser. If search traffic to that content is central, a server-rendered starter suits better.

## Structure

```
app/        wiring only: server, page rendering, menu, sitemap, error messages
core/       the project's essentials (home, products, checkout...) plus shared plumbing
features/   optional extras, one folder each (a payment method, reviews, a blog)
scripts/    new, remove, replace, switch, migrate, check
```

- **Core** is what the project can't work without. It works on its own.
- **Features** can be added, removed, turned off or swapped. They use core; core never uses them. A feature fills slots that core pages offer.
- Core and every feature have the same shape: `manifest.json`, `frontend/`, `backend/` (with `db/migrations`). The manifest creates the pages, menu links, icons and slot content, so nothing is wired by hand.
- Why: files have assigned places, changes stay inside one folder, parts can be removed or replaced safely, and people can work on separate features without conflicts. The build checks these rules.

## Run

Needs the .NET SDK (10 or newer), Node.js 24+, and SQL Server once you store data. The first build downloads the C# libraries.

```bash
git clone https://github.com/codigoai-dev/starter-project-react-dotnet-sqlserver.git
cd starter-project-react-dotnet-sqlserver
npm install
npm run dev
```

Open http://localhost:3000 for a short manual page (`welcome.html`). Delete it when you build the home page. For production: `npm run build`, then `npm start` (set `PORT` or `ASPNETCORE_URLS` to change the address).

Behind a proxy that handles HTTPS, set `SITE_URL` to the public address, or form posts are refused.

## Add things

```bash
npm run new -- core products products   # a core page
npm run new -- pay_card --slot checkout.payment   # a feature that fills a slot
npm run new -- docs docs                # a feature with a public page
npm run remove -- docs                  # remove a feature cleanly
```

Turn a feature off with `"enabled": false` in its manifest. Upgrade one beside the working version with `npm run replace` and `npm run switch`.

## Database

```bash
cp .env.example .env     # put your connection string in it
npm run migrate          # creates the database and tables, and loads any sample data
```

No SQL Server yet? Install the free Developer or Express edition (Windows, Linux), or run it in Docker with your own strong password (this accepts Microsoft's license):

```bash
docker run -d -p 1433:1433 -e ACCEPT_EULA=Y -e MSSQL_SA_PASSWORD='<your-password>' mcr.microsoft.com/mssql/server:2022-latest
```

On a Mac with Apple silicon, add `--platform linux/amd64`. In Docker Desktop, under Settings, General, also choose **Apple Virtualization framework** with **Rosetta**; with other engines SQL Server can crash on start.

## Where things go

- Site name, description, private mode: `core/site.json` (`"mode": "private"` keeps the whole project out of search engines).
- Colors, fonts, spacing, error-page look: `core/frontend/styles/theme.css`.
- Menu and footer markup: `core/frontend/shell/`.
- Fixed text or data: `content/` in the module. Tests: `*.test.ts` or `*Test.cs` beside the code.
- Agents: read `AGENTS.md`.

## License

MIT, see `LICENSE`. Made by Aileen Suarez. See more at [codigoai.dev](https://codigoai.dev).
