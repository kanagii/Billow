# Billow
*Know every subscription. Never get surprised by a charge.*

Blazor WebAssembly PWA + Tailwind CSS + Supabase (Auth + Postgres with Row Level Security).

## 1. Set up Supabase (5 minutes)
1. Create a project at https://supabase.com.
2. Open **SQL Editor**, paste all of `schema.sql`, click **Run**.
3. **Project Settings > API**: copy the **Project URL** and the **anon public** key.
4. (Optional, easier testing) **Authentication > Providers > Email**: turn off "Confirm email".

> **Already ran an earlier `schema.sql`?** Run `migrations/002_billing_model.sql` and then `migrations/003_delete_account.sql` in the SQL Editor instead (002 converts your existing rows), **before** using this version of the app. New installs just run `schema.sql`.

## 2. Run locally
Requirements: .NET 8 SDK and Node.js 18+ (Node is only used to compile Tailwind).

```bash
# put your keys in wwwroot/appsettings.json (or: SUPABASE_URL=... SUPABASE_ANON_KEY=... bash scripts/write-appsettings.sh)
dotnet run          # first build runs `npm install` and compiles Tailwind
```
Open the printed URL, register, then press **Load demo data** to see sample subscriptions
(Netflix, Spotify, ChatGPT, iCloud, GCash Mobile Plan, and a free trial with 2 days left).

Tailwind live-watch while editing: `npm run watch:css` in a second terminal.

## 3. Deploy

The anon key is designed to be public in a browser app; **RLS in schema.sql is what protects data**. Never ship the `service_role` key.

### Azure Static Web Apps (recommended; uses `.github/workflows/azure-static-web-apps.yml`)
1. Push this folder to a GitHub repo.
2. In Azure Portal create a **Static Web App**, choose "Other"/custom build, and copy its deployment token.
3. In GitHub: **Settings > Secrets and variables > Actions** add `SUPABASE_URL`, `SUPABASE_ANON_KEY`, `AZURE_STATIC_WEB_APPS_API_TOKEN`.
4. Push to `main`. `wwwroot/staticwebapp.config.json` provides the SPA fallback.

### Vercel
1. Import the repo. Vercel reads `vercel.json` (build: `scripts/vercel-build.sh`, output: `publish/wwwroot`).
2. Add env vars `SUPABASE_URL` and `SUPABASE_ANON_KEY`, then deploy. (Needs Node for Tailwind; Vercel has it. The script installs .NET itself.)

### Netlify
1. New site from Git; `netlify.toml` sets the build command and publish dir. `_redirects` gives the SPA fallback.
2. Add the same two env vars under Site settings > Environment variables.

### After deploying
In Supabase **Authentication > URL Configuration**, set **Site URL** to your live URL (needed for email-confirmation links).

## Project map
| Path | Purpose |
|---|---|
| `schema.sql` | Table, constraints, indexes, RLS policies |
| `Models/Subscription.cs` | Supabase model + monthly normalisation + next-charge logic |
| `Services/` | `SubscriptionService` (CRUD, demo seed), auth state provider, session persistence, `GuideCatalog`, `Money` |
| `Pages/` | Login, Register, Dashboard, Subscriptions, Alerts, Savings |
| `Components/` | `PayPeriodPlanner`, `SubscriptionModal`, `TrialAlerts`, `CancellationGuides`, `UpcomingRenewals`, `SubscriptionCard`, `ToastHost` |
| `Layout/MainLayout.razor` | Mobile shell + bottom nav; fires trial toasts/notifications on app open |

## Notes
- Totals exclude free trials and paused/cancelled items; the dashboard separately shows what trials will add if not cancelled.
- Weekly = amount x 52 / 12 per month. Non-PHP amounts convert with the static rates in `Services/Money.cs` (edit them).
- Browser notifications fire when the app is opened (no server push), at most once per trial per day.
- **Payday planner** (Dashboard): set your paydays in Settings (for example the 15th and the last day) and Billow splits bills by pay period: what's still due before your next payday, how much to keep in each wallet (GCash, Maya, card), the share of your pay it takes (if you enter take-home pay), and a warning when one period carries 65% or more of upcoming bills. Paydays are saved in the browser, so no database change is needed. Logic: `Services/PayPeriods.cs`, tests: `tests/Billow.Tests/PayPeriodsTests.cs`.
- Cancellation steps are best-effort guidance and may drift as services change their menus.
