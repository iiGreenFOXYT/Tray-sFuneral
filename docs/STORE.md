# Publishing to the Microsoft Store

The app is not ready to submit until the placeholders below are replaced and the checks at the end pass on a real Windows machine.

## 1. Reserve the name

1. Sign in to [Partner Center](https://partner.microsoft.com/dashboard) with a Windows developer account (individual or company).
2. Go to **Apps and games**, choose **New product**, then **MSIX or PWA app**.
3. Reserve **Tray's Funeral**. If you want a separate Arabic Store name, reserve it as well; the in-app name stays "Tray's Funeral" in both languages (`AppDisplayName` in `Strings/*/Resources.resw`).

## 2. Set the package identity and publisher

`Package.appxmanifest` holds clearly marked placeholders:

```xml
<Identity Name="TraysFuneral.Placeholder" Publisher="CN=PLACEHOLDER-REPLACE-WITH-PARTNER-CENTER-PUBLISHER" Version="1.0.0.0" />
<PublisherDisplayName>PLACEHOLDER publisher display name</PublisherDisplayName>
```

In Partner Center open the app, then **Product management** and **Product identity**. Copy these three values into the manifest:

| Partner Center | Manifest |
| --- | --- |
| Package/Identity/Name | `Identity Name` |
| Package/Identity/Publisher | `Identity Publisher` (the full `CN=...` string) |
| Package/Properties/PublisherDisplayName | `PublisherDisplayName` |

Visual Studio can do the same: right-click the project, **Package and Publish**, **Associate App with the Store**. Check the manifest afterwards and commit it; the `Package.StoreAssociation.xml` file it creates stays out of git.

Keep the last part of `Version` at 0 (for example `1.0.1.0`) and raise the version for every submission.

## 3. Build the MSIX

Visual Studio 2022 or later, with the **Windows application development** workload:

1. Set the configuration to **Release**.
2. Right-click the project, **Package and Publish**, **Create App Packages**.
3. Choose **Microsoft Store** under the reserved name, select **x64** and **ARM64**, and create the packages.
4. Upload the `.msixupload` file from `AppPackages\` in the submission.

From a Developer PowerShell, one platform at a time:

```powershell
msbuild TraysFuneral.csproj /restore /p:Configuration=Release /p:Platform=x64 `
  /p:GenerateAppxPackageOnBuild=true /p:UapAppxPackageBuildMode=StoreUpload `
  /p:AppxBundle=Never /p:AppxPackageSigningEnabled=false
```

Repeat with `/p:Platform=arm64` and upload both files.

## 4. Signing

The Store signs the package. You do not need a certificate to submit, and none should ever be committed (`.gitignore` blocks `*.pfx`). For a local install outside the Store, Visual Studio deploys with its own test certificate when you press F5.

## 5. Restricted capabilities

The manifest asks for two:

- `runFullTrust`: standard for a desktop app.
- `unvirtualizedResources`: needed by the startup manager. Without it, MSIX sends the app's registry writes to a private copy, so disabling a startup app would look done in the app but Windows would still start it. On Windows 11 the manifest limits this to the `Run`, `Run_TraysFuneralDisabled` and `Explorer\StartupApproved` keys; Windows 10 only supports turning it off for all of HKCU.

Partner Center asks why. Suggested text: "Tray's Funeral is a startup manager. It enables and disables the user's startup apps by writing the same HKCU StartupApproved values that Task Manager and Settings use. These writes must reach the real registry for Windows to honour them."

## 6. Before you submit

- Replace the placeholder art in `Assets/` (the current PNGs are flat placeholders at the right sizes). Add scale variants (100, 125, 150, 200, 400) and an `.ico` with 16, 20, 24, 32, 48 and 256 pixel images for the tray.
- Run the Windows App Certification Kit on the package.
- Write the Store listing in English and Arabic: description, at least one screenshot per language, and search terms. Say plainly that the app ends other apps and changes startup settings.
- Add a privacy policy URL. The app sends nothing over the network, but the Windows App SDK may send diagnostic data to Microsoft (see THIRD-PARTY-NOTICES.md).
- Fill in the age rating questionnaire and pricing.
- Install the Store build on a clean Windows 10 and Windows 11 machine and go through the checklist in the pull request that added this file.
