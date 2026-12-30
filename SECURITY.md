# Linkdrop trust model

Use on trusted PCs and networks. The receiver listens on IPv4 interfaces. Limit inbound access with a firewall. No firewall settings are changed by the app.

## Pairing and delivery

A QR code contains LD1, comma-separated IPv4 addresses, the SHA-256 certificate fingerprint, a random 256-bit bearer credential and the computer name, separated by pipes. Treat it as a password. All phones paired to one PC share its credential. Use **Settings → Disconnect all phones** if it leaks. Re-pair the phones you trust.

Windows stores its certificate, phone credential and browser key under %LOCALAPPDATA%/Linkdrop with current-user DPAPI protection. Each Windows account has separate data, including with an all-users installation. Only the account at the physical console accepts requests. Administrators and software running in the same account are outside this protection. Android stores pairing data and links saved on the phone in app-private preferences with backup disabled. Losing the Windows identity requires pairing again. Forget stale entries on Android.

UDP discovery sends LD1? and receives LD1, fingerprint and hostname separated by pipes. Nearby machines can see this metadata. Discovery replies are untrusted. Android checks the exact scanned certificate before sending the bearer credential. GET /status checks readiness and tells paired phones which supported browsers are installed, open, active and default. It does not share window titles or pages. POST /send accepts one UTF-8 HTTP(S) URL up to 8192 bytes.

## Opening links

Links wait in the app until someone acts on the PC. An **Open now** request also needs local approval unless the user has selected **Allow until I exit** for that phone. After that, its Open now links launch without review in the browser chosen on the phone. A phone can only name a supported browser, not a program or command. Permission is held in memory and is never saved. It ends on exit, account switching, **Stop** or **Disconnect all phones**.

The Android app sends its model name and a random identifier created for each paired PC. The identifier separates phones in the interface. It is not a separate credential, because every paired phone shares the PC's bearer credential. Anyone with both that credential and an allowed identifier could open links automatically. Allow automatic opening only for phones you trust.

## Browser version

GET /, /app.js, /app.css and /icon.png on port 47321 are public to devices that can reach the PC. They contain no credential, computer name or links. Every other request needs the bearer credential.

The code under **iPhone & others** is a link with the credential after the # sign. Browsers do not send that part to a server. The page stores the credential in that browser's local storage, unencrypted, and removes it from the address bar. Treat the code and copied link as a password. Use **Disconnect all phones** if either leaks.

The Android app checks the PC's exact certificate. A browser cannot, so it shows a warning and the user decides whether to continue. Someone who controls the network could present a fake page at that moment and capture the credential. Open the page for the first time only on a trusted network, or use Tailscale.

## Browser bridge

The optional popup uses POST /inbox and POST /inbox/{id} on 127.0.0.1 port 47322. The receiver checks the extension origin and a random 256-bit browser key, and rejects remote requests on these routes. The key is unique to each Windows account, so loading the extension in another account does not grant access. The public manifest key fixes the extension ID. The extension keeps the browser key unencrypted in that browser profile's local storage. Treat it as a password. Local software that obtains the key could read or dismiss links. **Disconnect all phones** does not change the browser key. Avoid sharing sensitive URLs on an untrusted PC. Waiting links are stored on the PC, encrypted for the current Windows account, until they are opened or removed. Uninstalling keeps them unless you choose to delete your data. Browsers may retain opened links in history.

Report issues privately to the repository owner. Remove URLs, credentials, browser keys and QR codes from reports.
