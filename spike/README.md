# TV protocol spike

A throwaway console app that checks how your TV behaves before the plugin is built.
You need the .NET 8 SDK (or newer), with the PC and the TV on the same network.

## 1. On the TV

Menu names vary between models and firmware versions.

- **Find the IP and MAC address:** Settings > General > Network > Network Status > IP Settings.
  If the MAC address is not there, look in Settings > Support > About This TV, or in your router's device list.
  Use the MAC of the connection the TV is really using (Wi-Fi and cable have different ones).
- **Enable "Power On with Mobile":** Settings > General > Network > Expert Settings.
  Without it, step 6 cannot work.

## 2. Build (PowerShell, from the repository root)

Turn the TV on, put your own IP and MAC in the first two lines, then paste:

```powershell
$tv  = "192.168.1.50"
$mac = "AA:BB:CC:DD:EE:FF"
dotnet build spike/TizenSpike
function spike { dotnet spike/TizenSpike/bin/Debug/net8.0/TizenSpike.dll @args }
```

If Windows Firewall asks about `dotnet`, allow it on private networks.

## 3. Pair

```powershell
spike info $tv
spike pair $tv
```

Choose **Allow** on the TV. `pair` listens for 30 seconds and then prints the token.

If it says the TV refused the device, open Device Connection Manager > Device List on the TV
(usually under Settings > General > External Device Manager), remove or allow `StreamDeck2Tizen`,
and run `pair` again.

> **Keep the token private.** Anyone on your network who has it can control the TV.
> Mask it (for example `1234****`) everywhere it appears before posting output publicly.

## 4. Send a key twice

```powershell
$token = "paste-the-token-here"
spike key $tv $token KEY_MUTE
spike key $tv $token KEY_MUTE
```

The TV should mute and then unmute, **without showing a prompt again**.

## 5. Find the renderer, then watch the TV switch off

```powershell
spike ssdp
```

Find the line that starts with your TV's IP and copy its `LOCATION` address into the next command.
If your TV is not listed, leave the address out.

```powershell
spike watch $tv "paste-the-LOCATION-address-here"
```

While it runs, turn the TV off with its **physical remote** and keep watching for **at least 10 minutes**.
Do not unplug the TV. Keep this window open for the next step.

## 6. Wake the TV

After the 10 minutes, open a **second** PowerShell window in the repository root and paste
(with your own MAC):

```powershell
$mac = "AA:BB:CC:DD:EE:FF"
dotnet spike/TizenSpike/bin/Debug/net8.0/TizenSpike.dll wol $mac
```

Note whether the TV turns on and how long it takes. Then stop `watch` with Ctrl+C.

## 7. Optional: see how a forgotten pairing looks

With the TV on, remove `StreamDeck2Tizen` from its Device List (see step 3). Then, in the first
PowerShell window, send a key with the **old** token:

```powershell
spike key $tv $token KEY_MUTE
```

Note whether the TV shows a prompt, and copy the printed output. To control the TV again, repeat step 3.

## 8. Paste back your results

```text
TV model:
TV connected by (Wi-Fi / cable):
"Power On with Mobile" enabled (yes / no):

info output:

pair output (token masked):

key: did mute toggle both times? Any prompt the second time?

ssdp output:

watch output (the lines around every change, with times):

When I pressed Off (time):
wol: did the TV turn on, and after how many seconds?

forgotten pairing (optional): did the TV show a prompt? key output (token masked):

Anything else that looked odd:
```
