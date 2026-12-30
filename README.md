# Linkdrop

Send a video link from Android, iPhone or any device with a browser to a Windows PC over Wi-Fi or Tailscale. No chat, account or hosted relay is required by Linkdrop. Save links on the PC for later, or ask it to open them right away.

![Linkdrop on Windows with saved links and an Open now request](inbox.png)

**[Download the latest release](https://github.com/jpmb0816/linkdrop/releases/latest)**

## First connection

1. Extract the release ZIP. Run **Linkdrop-1.0.0-x64.msi** on each PC. Keep **Only me** unless every Windows account needs the app. Choose whether to add a desktop shortcut and start Linkdrop at sign-in. Leave **Open Linkdrop now** checked on the final screen and click Finish to open it. The unsigned installer includes the x64 .NET runtime.
2. Connect both devices to the same LAN or sign into your tailnet on both. Start Tailscale on Windows **before pairing** so its IPv4 address is in the QR code.
3. Transfer **Linkdrop.apk** to Android 9 or newer and install it. This is a locally debug-signed build. Only allow installation from a source you trust.
4. On Windows open **Add phone**. On Android tap **Add PC**, allow the camera, and scan the private QR code. Repeat for each PC. Scan a fresh code to update a PC's addresses or credentials.
5. Share text from another app to **Linkdrop**, or open Linkdrop directly and type or paste a full HTTP or HTTPS link. Review the URL, choose **Save for later** or **Open now** for that computer, and tap **Send**.

The share target takes the first web address in shared text. Some apps add punctuation or share a file instead. Use Copy link and Paste if needed. The receiving browser uses its own sign-in and media settings. Linkdrop transfers only the URL.

## Save for later and Open now

Android remembers the last choice for each PC. Tap **Open in** to choose the browser on that PC: the default, the active one, or a specific browser. Each browser is listed as active, open or closed. You can choose a closed browser and Linkdrop starts it. If the chosen browser is no longer installed, the default is used.

- **Save for later** (default) stacks links on the PC, grouped by phone. Open them one at a time or use **Open all**.
- **Open now** asks the PC to open the link right away. Windows shows the first request with three choices:
  - **Open once** opens this link only.
  - **Allow until I exit** opens this link and later Open now requests from that phone. Select **Stop** to end this early.
  - **Save for later** leaves the link in the list.

Android reports whether the link was opened or saved. Both saved links and unanswered Open now requests stay on the PC until you open or remove them, even after you exit Linkdrop or restart Windows. The list holds 50 links. When it is full, open or remove some on Windows and send again. Exiting Linkdrop ends automatic opening permissions.

## iPhone, iPad and other devices

Any device with a modern browser can use the browser version. There is nothing to install, and the page comes straight from your PC.

1. In Linkdrop on Windows, open **Add phone** and choose **iPhone & others**.
2. Connect the device to the same Wi-Fi. For Tailscale, connect both devices and click **Use Tailscale instead**.
3. Scan the code with the device's camera and open the link. On a computer without a camera, use **Copy link instead**.
4. The browser warns that it does not recognize the PC's private certificate. Continue only on a network you trust. Then bookmark the page.

The page shows the PC and browser status, and offers the same **Save for later**, **Open now** and browser choices as Android. **Save on this device** keeps links in that browser.

Some limits come from browsers. The page does not appear in the iPhone share menu, so copy the link and tap **Paste**. It cannot open while the PC is off. Each page connects to one PC, so bookmark one page per PC. Private browsing may forget the connection and saved links. If the PC's address changes, scan the code again.

## Android dashboard

**Dashboard** shows online, offline and paired computer counts. Tap the refresh icon beside My PCs for a new check or **Add PC** to scan another pairing code. Sending is disabled during the initial check and for offline devices. Opening Linkdrop through the share sheet skips the summary to keep the link and destination buttons near the top.

**Guide** walks through pairing, sending and browser selection. Expand a question for help with offline devices, Tailscale, installing the extension or disconnecting a phone. **About** shows the app version, permissions, privacy details and QR library credits. The sun or moon button lets you choose **System default**, **Light** or **Dark**. Your draft stays available across tabs. **Save on this phone** keeps up to 50 links in the app, even while a PC is offline. Tap **Choose** on a saved link, then **Send**. Sent links leave the list.

To update from the first Android build, install the new APK over the previous one using the same signing key. The displayed version is 1.0.0 and the internal Android version code is 6.

## Windows installation and maintenance

Setup offers two scopes:

| Scope | Program folder | Administrator approval |
|---|---|---|
| **Only me** (default) | `%LOCALAPPDATA%\Programs\Linkdrop` | No |
| **Everyone on this PC** | `%ProgramFiles%\Linkdrop` | Yes |

With either scope, each Windows account has its own pairings, PC identity, browser key, theme and links. Pair phones separately in each account. For an all-users installation, the desktop shortcut and sign-in startup options apply to everyone. Use the same scope when upgrading. To change scope, uninstall first and keep your data.

Only the account at the PC's physical screen receives links. Linkdrop pauses in other signed-in accounts and in Remote Desktop sessions. Switching accounts also ends automatic opening permissions.

Keep the MSI for repairs. Setup closes Linkdrop if it is running. After an install, update or repair, the last page offers to open it again. Uninstalling never restarts it. Waiting links are kept.

- **Repair** — Open the same MSI, choose **Repair** and follow the steps to restore missing program files and shortcuts.
- **Update** — Run the newer MSI with the same scope. It replaces the previous installation and preserves pairings and theme. Updates are manual. Older installers cannot downgrade a newer installation.
- **Uninstall** — Use Windows Settings → Apps → Installed apps → Linkdrop → Uninstall. Standard removal keeps the PC identity, phone access, browser key and theme for reinstalls.
- **Erase data too** — Run the installed version's MSI, choose **Uninstall** and check **Also delete my phones, saved links and settings**. This removes Linkdrop's known files in `%LOCALAPPDATA%\Linkdrop`, including temporary files. Data in other Windows accounts is kept. Unrelated files are left untouched. Reinstalling after this requires fresh pairing.

The portable version shares these settings. Exit any portable copy before switching to the MSI. The uninstaller leaves separately downloaded portable copies, manually created startup shortcuts, browser extensions and Android installations alone. Remove the extension in each browser and forget the PC in Android if retiring a device.

For unattended installation use `msiexec /i Linkdrop-1.0.0-x64.msi /qn`. Append `AUTOSTART=1` for sign-in startup or `AUTOSTART=0` to turn it off during an upgrade. Silent installation is personal by default and never launches the app. For all users, run from an elevated prompt and add `ALLUSERS=1 MSIINSTALLPERUSER=""`. For unattended removal use `msiexec /x Linkdrop-1.0.0-x64.msi /qn`. Append `PURGEDATA=1` only for a full data reset.

## Choose the browser or window

- The **Links** page names your active browser, meaning the open one you used last, and your default. A filled dot means a browser is open and a hollow dot means it is closed. You can choose either. Linkdrop starts a closed browser for you.
- Choose **Open** for your default browser, or a detected Chrome, Edge, Firefox or Brave installation. The browser decides which window to use for these buttons.
- To pick an **exact Chrome or Edge window**, open `chrome://extensions` or `edge://extensions`, enable Developer mode and choose **Load unpacked**. Select the extracted **extension** folder. Pin Linkdrop in each browser profile you use. Keep the folder in place.
- Connect the extension once per browser profile. Click **Copy browser key** under **Settings** in the Windows app, open the extension, paste the key and choose **Connect this profile**. Treat the key as a password. **Disconnect this profile** removes it.
- After sending a link, switch to the desired window and click the Linkdrop toolbar icon, then **Open in this window**. This opens a new tab and removes the item from the inbox. Leave the item in the inbox until you do this.

The extension follows the [Chromium tabs API](https://developer.chrome.com/docs/extensions/reference/api/tabs). It queries the local inbox only when opened. The extension follows the browser color scheme. The Windows theme is under **Settings**: System, Light or Dark. Android has its own theme choice.

Close the Windows window to keep receiving in the tray. Click the tray icon or open Linkdrop again from Start to bring the existing window forward. Right-click the tray icon and select **Exit** to stop receiving. Waiting links are kept.

Sign-in startup is optional and starts Linkdrop quietly in the tray. The installer registers it for the scope you selected. Manage an existing entry under **Settings → Apps → Startup**. If you created your own Startup folder shortcut before upgrading, remove that shortcut to avoid a second launch request.

## Finding a computer

Android checks paired PCs every eight seconds while open. LAN broadcasts find nearby names and updated addresses. Each online result requires an authenticated HTTPS response. A PC can go offline between checks. No link is queued or automatically retried. If delivery is uncertain, check the PC before resending.

Tailscale uses direct checks of paired IPv4 addresses. Linkdrop does not enumerate unpaired tailnet devices. If Tailscale joined later, scan again or tap **…** on a paired computer and enter its [Tailscale IPv4 address](https://tailscale.com/docs/reference/reserved-ip-addresses). Choose **Remove PC** there to remove a saved PC.

If a PC stays offline, check that it is awake, both devices have network access and the Windows app is running. Guest Wi-Fi isolation or a VPN may block broadcast discovery. A saved reachable IP still works. Allow incoming TCP 47321 from your trusted devices in Windows Firewall and tailnet policy. UDP 47321 is optional for LAN discovery. Keep TCP 47322 on loopback. Do not forward these ports on your router.

If the extension asks for a browser key, copy it from the Windows account you are using now. For other extension errors, confirm you loaded the provided folder with its original manifest key, the receiver is running and the browser permits loopback connections. Restart the popup to refresh.

## Build and test

Use Windows x64, PowerShell, .NET 10 SDK, WiX Toolset 3.14, JDK 17, Android SDK platform 35 and build-tools 35.0.1. Set ANDROID_HOME to the SDK root. Put java, javac, jar and keytool on PATH. The first build downloads QRCoder and ZXing. Run from the repository root.

```powershell
dotnet restore windows -r win-x64
dotnet publish windows -c Release -r win-x64 --self-contained true --no-restore -o dist/Windows
powershell -File android/build.ps1
powershell -File tests/run.ps1
node --check extension/popup.js
powershell -File installer/build.ps1 -Version 1.0.0
powershell -File tests/installer.ps1
powershell -File package.ps1
```

For each new release publish into a clean staging folder, bump the three-part version in the app and MSI, and keep the upgrade code fixed. Never redistribute changed files under the same version. The installer test temporarily installs a separate **Linkdrop Installer Test** fixture, then checks repair, upgrade, downgrade rejection, settings retention and removal. It covers the personal scope only. Test **Everyone on this PC** manually with administrator approval and a second Windows account. Logs go to `installer/bin`.

The receiver tests use their own ports, so Linkdrop can stay open. The networking tests use temporary credentials, loopback and the Android networking class on a desktop JVM. They check authorization, URL validation, TLS pinning, delivery, saved and Open now links, revocation, and extension route and browser key checks. They do not emulate Android, browser UI or routing. For a manual check, pair two PCs, stop one and verify its Send button disables. Send from both the share sheet and the text field. Try both send modes and each Windows approval choice. Try two browser windows. Repeat with Wi-Fi disabled on the phone and Tailscale connected. Revoke access and verify the old pairing stops working.

The Android script creates an ignored local debug key. Keep it for upgrades on your devices. For public distribution, sign the aligned APK with a private release key outside the repository and sign the Windows binary. Never publish signing keys, personal QR codes or local credentials.

## Project layout

- **android/** contains the share activity, manual composer, QR scanner and network client.
- **windows/** contains the WPF tray app, Kestrel receiver and local tests.
- **installer/** generates the personal or all-users MSI from the published Windows files.
- **extension/** contains the optional Manifest V3 popup.
- **tests/** contains the cross-platform protocol check.
- **notices/** contains third-party license information for QRCoder 1.7.0, ZXing core 3.5.3 and the bundled runtime.

Read [SECURITY.md](SECURITY.md) before using Linkdrop on shared networks.

## License

Linkdrop is available under the [MIT License](LICENSE). Bundled components keep their own licenses, listed in **notices/**.

