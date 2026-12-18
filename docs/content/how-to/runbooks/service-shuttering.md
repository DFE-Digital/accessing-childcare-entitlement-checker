---
title: Service shuttering
layout: sub-navigation
order: 9
sectionKey: How-to guides
includeInBreadcrumbs: true
eleventyNavigation:
  parent: Runbooks
  key: Service shuttering
---
Follow this runbook to manually shutter the web application and display a static, GOV.UK-branded "Service Unavailable" page. This is typically used during planned maintenance windows or during severe emergency service degradation.

This project supports two different kinds of shuttering: Manual and Automatic

## Prerequisites
- Admin access in GitHub

## Manual Shuttering 

Is controlled entirely via Azure Front Door routing. The static shutter page is hosted securely in a low-cost, locked-down Azure Storage Account container and is automatically kept up-to-date by the main CI/CD deployment pipeline.

We have two methods for manually toggling the shutter state:

1. **GitHub Actions Workflow (Recommended)** - Automated trigger using GitHub UI.
2. **Azure Portal (ClickOps)** - Manual configuration through the Azure Portal interface.

Note: Azure FD can take ~15 minutes to apply changes, due to cache clearance

## Automatic Shuttering

In the case where the main app service becomes unhealthy (is killed/stopped/consisently returns 500) then the site will automatically fall back to the static shutter page. This is immediate and does not take 15 minutes. 

*in the event where you need rapid shuttering without 15 minute window, you can manually kill the service in azure* 

## Using GitHub Actions Workflow (Recommended)

This method utilizes the central **SERVICE_SHUTTERED** GitHub environment variable. Setting this variable and then triggering the workflow automatically runs the necessary Azure CLI commands securely, keeping the environment variables, workflow, and Terraform configurations perfectly in sync.

### Step 1: Update the SERVICE_SHUTTERED GitHub Environment Variable

1. Navigate to the repository on GitHub.
2. Go to **Settings** > **Environments** in the left-hand menu.
3. Select the environment you wish to modify (e.g., `development`, `test`, `staging`, `production`).
4. Under **Environment variables**, locate `SERVICE_SHUTTERED`.
5. Click **Edit** and set its value to:
   - `true` (to enable the shutter page)
   - `false` (to restore normal operations and route to the web app)
6. Click **Save**.

### Step 2: Run the Shutter Service Workflow

While a full deployment will also apply the shutter state, you can run the **Shutter Service** workflow to apply the change instantly (in about 10 seconds):
1. Click the **Actions** tab at the top of the page.
2. In the left-hand sidebar under **All workflows**, select **Shutter Service**.
3. On the right-hand side, click the **Run workflow** dropdown button.
4. Select the target environment matching the environment variable you edited in Step 1.
5. Click the green **Run workflow** button to execute.

This workflow will perform the following actions:
- Authenticate securely to Azure via OpenID Connect (OIDC).
- Automatically resolve the correct Azure resource group and Front Door route names for your selected environment.
- Read the environment's `SERVICE_SHUTTERED` GitHub variable.
- **For Shuttering (`SERVICE_SHUTTERED` is true)**:
  - Safely update the Front Door Route (`<prefix>-web-fd-route`) to forward traffic to the `shutter-origin-group`.
  - Set the route's **Origin path** to `/shutter` so assets are fetched from the correct container directory.
  - Associate both the `SecurityRules` and `ShutterRules` rule sets, ensuring that critical security redirects remain functional while the site is shuttered.
- **For Restoring (`SERVICE_SHUTTERED` is false)**:
  - Revert the Front Door Route to point back to the main App Service `web-fd-origin-group`.
  - Clear the route's **Origin path** (sets it to empty).
  - Restore the route's association to use only the `SecurityRules` rule set.

## Manual Toggle via Azure Portal (ClickOps)

> [!WARNING]
> **Operational Drift Warning:** Changing the shutter state manually in the Azure Portal will cause configuration drift. The next automated Terraform deployment (`deploy-environment.yml`) will overwrite these manual changes to match the value of the `SERVICE_SHUTTERED` GitHub environment variable. If you perform a manual Portal override, you **must** also update the `SERVICE_SHUTTERED` variable in GitHub to keep them aligned.

Use this method if you do not have permission to run GitHub Actions workflows or prefer using the graphical user interface.

### Step 1: Locate the Front Door Profile

1. Log into the [Azure Portal](https://portal.azure.com).
2. Search for **Front Door and CDN profiles** in the global search bar.
3. Select the Front Door profile for your target environment (named `<prefix>-web-fd-profile`, e.g., `s279p01-web-fd-profile`).

### Step 2: Open the Front Door Manager

1. In the left-hand navigation pane under **Settings**, click on **Front Door manager**.
2. Locate the main route in the routing table, named `<prefix>-web-fd-route` (e.g., `s279p01-web-fd-route`).

### Step 3: Edit the Route to Shutter the Site

1. Click the **...** (three dots) button at the right-hand end of the route row and click **Edit route**.
2. Scroll down to the **Routing details** section:
   - **Origin group**: Change the selection from the default web origin group (`<prefix>-web-fd-origin-group`) to the shutter origin group (`<prefix>-shutter-fd-origin-group`).
   - **Origin path**: Type `/shutter`.
   - **Rules**: In the rules dropdown, ensure both `<prefix>SecurityRules` and `<prefix>ShutterRules` are selected. (Do not de-select `<prefix>SecurityRules` as it contains critical security.txt redirect paths).
3. Click the **Update** button at the bottom of the page.
4. Click **Save** on the Front Door manager page to commit and propagate the changes globally.

### Step 4: Revert the Changes to Restore the Site

To restore normal operations and route traffic back to the main App Service:
1. Go back to the **Front Door manager** and edit the route `<prefix>-web-fd-route`.
2. Scroll to the **Routing details** section:
   - **Origin group**: Change back to `<prefix>-web-fd-origin-group`.
   - **Origin path**: Delete the text `/shutter` so that the field is **blank/empty**.
   - **Rules**: De-select `<prefix>ShutterRules` so that only `<prefix>SecurityRules` remains selected.
3. Click **Update** and then **Save** to apply the changes.

## Post-Failover Validation Checks

Once either method is executed, wait **1–2 minutes** for the DNS and routing configurations to propagate globally across Azure Front Door edge POPs, then perform the following validation:

1. **Verify Anonymous Shutter Access:**
   - Open a browser in incognito mode and navigate to your service URL: `https://[your-service-domain]/`
   - You should see the GOV.UK-branded "Sorry, the service is unavailable" page.
2. **Verify Route Rewriting (Deep Paths):**
   - Navigate to a nested path: `https://[your-service-domain]/some-random-page-path`
   - The address bar should remain `/some-random-page-path`, but the content served must still be the GOV.UK "Sorry, the service is unavailable" page.
3. **Verify Strict Security Isolation:**
   - Try accessing the Storage Account blob URL directly (e.g. `https://<account>.blob.core.windows.net/shutter/index.html`).
   - It **must** return an HTTP `403 Forbidden` response, verifying that anonymous public access is correctly blocked and that only Azure Front Door is authorized to read the content.
