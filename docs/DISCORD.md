# Discord widget

The **Discord** widget shows your current voice channel and its members, your servers and their voice channels, and
Discord notifications. With **control** turned on it also mutes, deafens, leaves and joins.

DeskMate talks to the Discord desktop app running on the same computer, through Discord's local connection. Nothing
goes through a DeskMate server, and the phone never contacts Discord.

Requirements: the Discord **desktop app** (not the browser version) running and signed in on the computer that runs the
DeskMate agent.

## 1. Get on the tester list

DeskMate signs in through one shared Discord application, **DeskMate**. Discord only lets an unapproved app use its
local voice controls for the app's testers (up to 50 people), so:

1. Send your Discord username to the person who shared DeskMate with you. They add you under **App Testers**.
2. Accept the invite. Discord sends it as a message or email from Discord; you can also accept it on the
   [Team Invites](https://discord.com/developers/teams) page of the Developer Portal.

## 2. Connect

1. Open the DeskMate settings page, choose **General** and find the **Discord** card.
2. Turn on **Connect to Discord** and save.
3. Discord shows an approval window ("DeskMate wants to access your Discord"). Click **Authorize**. This happens
   once; the login is kept in `discord-token.json` next to your settings and renewed automatically.

The card shows *Connected as …* when it worked. If it says your account isn't on DeskMate's tester list, step 1 isn't
finished yet: accept the invite, then turn **Connect to Discord** off and on.

### Using your own Discord app instead

Under **Advanced: use my own Discord app** you can enter your own application's **Client ID** and **Client secret**.
Leave both empty to use DeskMate. To make your own app:

1. Open the [Discord Developer Portal](https://discord.com/developers/applications) and click **New Application**.
   Keep it a personal app (not owned by a Team).
2. In **OAuth2**, under **Redirects**, add exactly `http://127.0.0.1` and save. Leave **Public Client** off.
3. Copy the **Client ID**, click **Reset Secret** and copy the **Client Secret**.
4. Add your friends' accounts under **App Testers** (you, as the owner, are allowed already).

### Sharing DeskMate (for the owner of the DeskMate app)

The shared app's Application ID is in the source (`DiscordMonitor.BuiltInClientId`). Its client secret is not: put it in
`discord.secret` in the signing folder and `build-release.ps1` builds it into the exe. Shipping it is safe enough because
Discord only lets the app's App Testers log in. App settings in the Developer Portal: a personal app, redirect
`http://127.0.0.1`, **Public Client** off, every friend's account under **App Testers**.

Discord no longer accepts the `rpc.voice.read` and `rpc.voice.write` scopes by name for new apps ("Invalid scope"), so
DeskMate asks only for `rpc` and `rpc.notifications.read`; Discord still includes both voice scopes in the login.

## 3. Add the widget

Add a **Discord** widget to a page in the editor. Options:

| Option | Meaning |
|---|---|
| Channels | Show your servers as tiles; tap one to see and join its voice channels |
| Notifications | Show recent Discord notifications. DeskMate only asks Discord for them, and only sends them to the phone, while a widget with this option on is on an enabled page |
| Control | Allow mute, deafen, leave and join from the phone. **Off by default** |

Without **Control** the widget only displays state. Joining works only for voice channels the agent already listed.

### A52 full-page voice controls

With `layout: "page"`, the call bar shows a grey microphone and headphones when the mic and sound are on. Muting or deafening switches the corresponding control to its red slashed icon. Member tiles use the same slashed icons, with deafened taking precedence when both flags are set.

The four supplied SVGs live in `android/app/src/main/assets/www/widgets/discord-voice-icons.js`. The Discord page in `widgets/pc.js` selects them from Discord's reported state. Rebuild and install the Android APK to update the phone. The desktop layout preview embeds the same modules when the Windows agent is built.

On a mute or deafen tap, the button and your call tile update together. The panel then uses the voice settings returned by Discord. If the request fails, the panel drops the pending change and refreshes its state. The agent identifies your tile by your authenticated Discord user ID, so nicknames and duplicate names work. Server-enforced mute and deafen still appear on your tile, and other participants' badges follow their own channel voice states.

Deploy both the Windows agent and Android app for this behavior. Older agents omit the self-member marker, so the phone falls back to their polled member badges.

## What is requested

The login asks for `rpc` and `rpc.notifications.read`; Discord adds `rpc.voice.read` and `rpc.voice.write` to it. All of
them act on your own account and only through the local app. The login token (and your own client secret,
if you entered one) stays on the computer and is never sent to the phone. See the Discord row in [PRIVACY.md](../PRIVACY.md) for the connections involved.

## Troubleshooting

| Problem | What to try |
|---|---|
| Widget says Discord is not connected | Start the Discord desktop app, then wait a few seconds; the agent retries on its own |
| "Invalid redirect" or similar login error | The redirect must be exactly `http://127.0.0.1` (no trailing slash, no port) |
| "Your Discord account isn't on DeskMate's tester list yet" | Ask the person who shared DeskMate to add you under **App Testers**, accept the invite, then turn **Connect to Discord** off and on |
| "Discord refused the client secret or the redirect" with your own app | Check the redirect and paste the current client secret |
| Login keeps failing after changing apps | Delete `discord-token.json` next to `config.json` to force a fresh login |
| Only some servers appear | The widget lists voice channels of the first 60 servers Discord reports, so servers beyond that do not appear. For fewer than 60: the list comes from the Discord app and is retried every minute, so wait a little or restart Discord |
| The login is not asked again after Cancel, a timeout or a wrong secret | On purpose: DeskMate stops instead of showing a new prompt every few seconds. Turn **Connect to Discord** off and on (or change the client ID or secret) to try again |
| Buttons do nothing | Turn on **Control** in the widget's options |
