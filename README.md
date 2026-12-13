# Free React + ASP.NET Core + SQL Server Starter Template

CodigoAi gives you and your coding agent a working foundation. Add the theme, sign-in and product features your app needs as you build. Starting with fewer assumptions leaves you free to choose your tools and can save agent credits on rework.

[Free React + ASP.NET Core + SQL Server starter template: details and setup](https://codigoai.dev/library/stacks/react-dotnet-sqlserver).

Related: [React + ASP.NET Core + Azure SQL](https://github.com/codigoai-dev/starter-project-react-dotnet-azure) · [Angular + ASP.NET Core + SQL Server](https://github.com/codigoai-dev/starter-project-angular-dotnet-sqlserver) · [React + Spring Boot](https://github.com/codigoai-dev/starter-project-react-springboot-postgres) · [All starter templates](https://codigoai.dev/library/stacks).

**Stack:** React (TypeScript with Vite), ASP.NET Core (C#), SQL Server.

Fixed public pages ship as HTML. Pages with data loaders serve metadata and load their content in the browser.

## Project structure

- `core/` owns the workflows the app needs to work and the utilities they share.
- `features/<name>/` holds optional modules. Core works with every feature turned off.
- `app/` connects the modules. Their manifests register pages, navigation and slots.

Follow [AGENTS.md](AGENTS.md) for module boundaries, project-specific security and how to verify changes.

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

## Add a module

```bash
npm run new -- core products products   # a core page
npm run new -- pay_card --slot checkout.payment   # a feature that fills a slot
npm run new -- docs docs                # a feature with a public page
npm run remove -- docs                  # remove a feature cleanly
```

Disable a feature in its manifest with `"enabled": false`. Use `npm run replace` and `npm run switch` to prepare and activate a replacement.

## Database

```bash
cp .env.example .env     # put your connection string in it
npm run migrate          # creates the database and tables, and loads any sample data
```

No SQL Server yet? Install the free Developer or Express edition (Windows, Linux), or run it in Docker with your own strong password (this accepts Microsoft's license):

```bash
docker run -d -p 127.0.0.1:1433:1433 -e ACCEPT_EULA=Y -e MSSQL_SA_PASSWORD='<your-password>' mcr.microsoft.com/mssql/server:2022-latest
```

On a Mac with Apple silicon, add `--platform linux/amd64`. In Docker Desktop, under Settings, General, also choose **Apple Virtualization framework** with **Rosetta**; with other engines SQL Server can crash on start.

## Where things go

- Set the site name, description and indexing policy in `core/site.json`. Use server-side access controls for private pages.
- Set shared styles in `core/frontend/styles/theme.css` and edit the menu and footer in `core/frontend/shell/`.
- Fixed text or data: `content/` in the module. Tests: `*.test.ts` or `*Test.cs` beside the code.

## License

MIT, see `LICENSE`. Made by Aileen Suarez. See more at [codigoai.dev](https://codigoai.dev).
