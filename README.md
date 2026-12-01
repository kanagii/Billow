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
Open the printed URL and register. A new account opens the setup screen, where you tick the services you pay for
(Netflix, Spotify, ChatGPT Plus, iCloud+ and more) and enter each price and date. You can also skip it and add subscriptions by hand.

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

### After deploying: Supabase Auth settings
Billow sends password-reset links back to whatever address it is running on (`<app address>/reset-password`), so nothing is
hard-coded. Supabase only accepts those addresses if they are allow-listed. In **Authentication > URL Configuration**:

| Setting | Value |
|---|---|
| **Site URL** | Your live address, e.g. `https://your-app.azurestaticapps.net` (used by sign-up confirmation emails, and as the fallback for reset links) |
| **Redirect URLs** | `https://your-app.azurestaticapps.net/reset-password` and your local one, e.g. `http://localhost:5000/reset-password` (use the port `dotnet run` prints; add `https://localhost:<port>/reset-password` too if you use HTTPS locally) |

Then check **Authentication > Emails > Reset Password**: the template must keep the `{{ .ConfirmationURL }}` link
(the default does). Default rules: one link per email per 60 seconds; links expire after 1 hour (**Authentication > Providers > Email > Email OTP Expiration**). The built-in
email sender is rate-limited to a few emails per hour; for a demo with many resets, set up custom SMTP under
**Project Settings > Authentication > SMTP**.

If a reset URL is not allow-listed, Supabase sends the user to the Site URL instead; `index.html` forwards a recovery link
from there to `/reset-password`, so it still works as long as the Site URL is correct.

## Password reset flow
1. **Login > Forgot password?** opens `/forgot-password`. Billow calls `ResetPasswordForEmail` with `redirect_to = <app>/reset-password` (implicit flow). The page shows the same "check your email" message whether or not the account exists.
2. The email link goes through Supabase and lands on `/reset-password#access_token=…&type=recovery`. The page removes the tokens from the address bar, then `GetSessionFromUrl` opens a recovery session (stored like a normal session). Expired, used or invalid links show a "request a new link" state.
3. The user sets a new password (same 6-character minimum as sign-up). Billow calls `Auth.Update`, signs out, and shows Login with "Password updated".
4. Refreshing the reset page in the same tab keeps the form; opening `/reset-password` without a link shows how to get one.

## Project map
| Path | Purpose |
|---|---|
| `schema.sql` | Table, constraints, indexes, RLS policies, `delete_my_account()` |
| `migrations/` | Upgrades for databases created with an older `schema.sql` (002 billing model, 003 account deletion) |
| `tests/Billow.Tests` | xUnit tests for money, recurrence, trial conversion, payday planner and messages (`dotnet test tests/Billow.Tests`) |
| `Models/Subscription.cs` | Supabase model + monthly normalisation + next-charge logic |
| `Services/` | `SubscriptionService` (CRUD and card actions), `TrialConversion` (trial state and next charge), `ActionMessages` (friendly errors), `Finance`, `BillingSchedule`, `PayPeriods`, auth state provider, session persistence, `GuideCatalog`, `Money` |
| `Pages/` | Login, Register, Welcome (first-time setup), Dashboard, Subscriptions, Alerts, Savings, Settings |
| `Components/` | `PayPeriodPlanner`, `SubscriptionModal`, `TrialAlerts`, `CancellationGuides`, `UpcomingRenewals`, `SubscriptionCard`, `ToastHost` |
| `Layout/MainLayout.razor` | Mobile shell + bottom nav; fires trial toasts/notifications on app open |

## Notes
- Totals exclude running free trials and paused/ended items; the dashboard separately shows what auto-renewing trials will add if not cancelled.
- When a trial's end date passes it converts automatically: with auto-renew on it counts as paid from that date (next charge one cycle later, in totals, alerts and the payday planner); with auto-renew off it shows as "Trial over" and is left out of totals. A trial ending today is still a trial. The stored row is updated to Paid the next time you edit it.
- Weekly = amount x 52 / 12 per month. Non-PHP amounts convert with the static rates in `Services/Money.cs` (edit them).
- Browser notifications fire when the app is opened (no server push), at most once per trial per day.
- **Payday planner** (Dashboard): set your paydays in Settings (for example the 15th and the last day) and Billow splits bills by pay period: what's still due before your next payday, how much to keep in each wallet (GCash, Maya, card), the share of your pay it takes (if you enter take-home pay), and a warning when one period carries 65% or more of upcoming bills. Paydays are saved in the browser, so no database change is needed. Logic: `Services/PayPeriods.cs`, tests: `tests/Billow.Tests/PayPeriodsTests.cs`.
- Cancellation steps are best-effort guidance and may drift as services change their menus.
