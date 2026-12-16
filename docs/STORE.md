# Publishing to the Microsoft Store

The app is not ready to submit until the placeholders below are replaced and the checks at the end pass on a real Windows machine.

## 1. Reserve the name

1. Sign in to [Partner Center](https://partner.microsoft.com/dashboard) with a Windows developer account (individual or company).
2. Go to **Apps and games**, choose **New product**, then **MSIX or PWA app**.
3. Reserve **Tray's Funeral**. If you want a separate Arabic Store name, reserve it as well; the in-app name stays "Tray's Funeral" in both languages (`AppDisplayName` in `src/TraysFuneral/Strings/*/Resources.resw`).

## 2. Set the package identity and publisher

`src/TraysFuneral/Package.appxmanifest` holds clearly marked placeholders:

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
4. Upload the `.msixupload` file from `src\TraysFuneral\AppPackages\` in the submission.

From a Developer PowerShell, one platform at a time:

```powershell
msbuild src/TraysFuneral/TraysFuneral.csproj /restore /p:Configuration=Release /p:Platform=x64 `
  /p:GenerateAppxPackageOnBuild=true /p:UapAppxPackageBuildMode=StoreUpload `
  /p:AppxBundle=Never /p:AppxPackageSigningEnabled=false
```

Repeat with `/p:Platform=arm64` and upload both files.

## 4. Signing

The Store signs the package. You do not need a certificate to submit, and none should ever be committed (`.gitignore` blocks `*.pfx`). For a local install outside the Store, Visual Studio deploys with its own test certificate when you press F5.

## 5. Restricted capabilities

The manifest asks for two:

- `runFullTrust`: standard for a desktop app.
- `unvirtualizedResources`: needed by the startup manager and by "Show all icons". Without it, MSIX sends the app's registry writes to a private copy, so disabling a startup app or showing an icon would look done in the app but Windows would not see it. On Windows 11 the manifest limits this to the `Run`, `Run_TraysFuneralDisabled`, `Explorer\StartupApproved` and `Control Panel\NotifyIconSettings` keys; Windows 10 only supports turning it off for all of HKCU (where "Show all icons" writes `Explorer\EnableAutoTray`).

Partner Center asks why. Suggested text: "Tray's Funeral manages startup apps and the notification area. It enables and disables the user's startup apps by writing the same HKCU StartupApproved values that Task Manager and Settings use, and its Show all icons switch writes the same HKCU NotifyIconSettings IsPromoted values that Settings, Taskbar writes. These writes must reach the real registry for Windows to honour them."

The manifest also declares a startup task (`TraysFuneralStartup`, disabled by default) for the Start with Windows setting.

## 6. Before you submit

- Check the icons and tiles on a real Start menu, taskbar and tray. They are generated from `assets/brand/` by `scripts/make-icons.py` at scales 100 to 400, with targetsize icons and a multi-size `.ico`. Use the logo and banner (or the Store logo at 300 by 300 and up) for the Store listing art.
- The brand art includes the Windows logo. Microsoft's trademark guidelines do not allow the Windows logo in another product's logo or icons, and certification may reject it; consider a version without it before you submit.
- Run the Windows App Certification Kit on the package.
- Paste the Store listing from [STORE-LISTING.md](STORE-LISTING.md), in English and Arabic. The screenshots are in `docs/screenshots/` (made by the `Screenshots` workflow, see [SCREENSHOTS.md](SCREENSHOTS.md)); the Store wants at least one per language.
- Add a privacy policy URL. The Store build sends nothing over the network: it is built without the updater (Velopack is referenced only when `WindowsPackageType` is `None`), and the Store updates it. The Windows App SDK may send diagnostic data to Microsoft (see THIRD-PARTY-NOTICES.md).
- Settings, Updates in the Store build only says that the Microsoft Store keeps it up to date.
- Fill in the age rating questionnaire and pricing.
- Install the Store build on a clean Windows 10 and Windows 11 machine and go through the checklist in the pull request that added this file.
