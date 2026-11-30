# WdcStore.Browser.Tests

The WdcStore in a real browser (Chromium, through [Playwright](https://playwright.dev/dotnet/)), on its three web
hosts: Blazor Server (`WdcStore.Blazor`), the WebAssembly app (`WdcStore.Server`) and the remote views
(`WdcStore.Remote`). Each test class starts its host on a free port of this machine, over a throwaway schema of the
PostgreSQL test database, and the same flows run on each:

- a sign-in with a wrong password;
- a purchase, from the product to the receipt;
- a reload (F5) that keeps the session and the screen;
- the browser's Back and Forward walking the application's history.

They cover what bUnit does not: the views' JavaScript, the session kept in the browser, the browser's history.

## Run

They run with the rest of the suite, and are skipped, with the reason, without the database or without Chromium.
Chromium is installed once per Playwright version, after a build:

```bash
dotnet build samples/WdcStore/WdcStore.Browser.Tests
pwsh samples/WdcStore/WdcStore.Browser.Tests/bin/Debug/net11.0/playwright.ps1 install chromium
# without PowerShell, the same with the Node.js that comes with the package (the folder under node/ is your platform):
cd samples/WdcStore/WdcStore.Browser.Tests/bin/Debug/net11.0/.playwright
node/darwin-arm64/node package/cli.js install chromium

source scripts/test-env.sh   # the database
dotnet test --project samples/WdcStore/WdcStore.Browser.Tests
```

On Linux, `install --with-deps chromium` also installs the system libraries the browser needs. CI runs them in the
`browser` job.
