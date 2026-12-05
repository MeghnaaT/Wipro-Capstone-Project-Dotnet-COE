# GitHub Actions CI Documentation

Workflow File: `.github/workflows/ci.yml`

## Triggers
- `push` to `main` and `develop`
- `pull_request` targeting `main` and `develop`

## Pipeline Stages (`ubuntu-latest`)
1. **Checkout:** `actions/checkout@v4`
2. **Setup .NET 10 SDK:** `actions/setup-dotnet@v4` (`10.0.x`) with NuGet caching (`cache: true`)
3. **Restore:** `dotnet restore backend/XYZEvents.slnx`
4. **Build Backend (Release):** `dotnet build backend/XYZEvents.slnx --no-restore --configuration Release`
5. **Run xUnit Tests (Release):** `dotnet test backend/XYZEvents.slnx --no-build --configuration Release --verbosity normal`
6. **Setup Node.js:** `actions/setup-node@v4` (`24`) with npm caching (`cache: 'npm'`)
7. **Install Frontend Dependencies:** `npm ci` in `frontend/xyz-events-client`
8. **Build React Frontend:** `npm run build` in `frontend/xyz-events-client`

## Security & Scope Notes
- Zero credentials, secrets, or connection strings are stored in `ci.yml`.
- Any failure in restore, build, test, or frontend build fails the workflow immediately.
- **Azure deployment is intentionally excluded** and deferred as a future phase.
