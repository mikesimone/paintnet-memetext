Meme Text

Classic meme text in one step: big white letters with a black outline and a drop shadow, previewed live on your canvas as you type.

[example image: docs/example.png]

Menu: Effects > Text Formations > Meme Text
Requires: Paint.NET 5.2 or newer (classic or Microsoft Store edition)
Download: https://github.com/mikesimone/paintnet-memetext/releases/latest


WHAT IT DOES

Type your text and it appears on the canvas right away, fully styled, so you can drag the dialog out of the way and see exactly what you'll get before you click OK. Defaults are the classic meme look (Impact, all caps, white with a black outline), and everything is adjustable:

- Text: multi-line, wraps automatically
- Font, font size, Bold, ALL CAPS
- Wrap width (as a percentage of the canvas or selection)
- Position: drag the crosshair to place the text anywhere
- Text color and outline color
- Outline width: locked at 5% of the font size, which looks right at any size. Uncheck the lock to set your own width.
- Drop shadow: on/off, color, opacity, distance, angle (dial) and softness

It remembers your last settings (everything except the text), so the next meme starts the way you left it.


HOW TO USE IT

1. Open your image. Optionally make a selection: the text is laid out and wrapped inside the selection, or across the whole layer if there isn't one. Tip: add a new layer first if you want to move or edit the text separately later.
2. Effects > Text Formations > Meme Text.
3. Type your text. Use Enter for a new line, or let it wrap.
4. Drag the Position crosshair to place it. The default is near the top.
5. Adjust size, colors and shadow to taste, then click OK.

For classic top text / bottom text, run the effect twice: once with the text at the top, once with it moved to the bottom.


INSTALLATION

Close Paint.NET before installing, then use any one of these:

Option 1: Installer (easiest)
Download MemeText-1.0.0.msi and double-click it. It installs for your user only, so no admin rights are needed, and you can uninstall it from Settings > Apps.

Option 2: Manual (zip)
Download MemeText-1.0.0.zip, extract MemeText.dll and copy it to:
  Documents\paint.net App Files\Effects
Create the "paint.net App Files" and "Effects" folders if they don't exist. This folder works for both the classic and Microsoft Store editions.

Option 3: All users (classic edition only)
Copy MemeText.dll to C:\Program Files\paint.net\Effects (this needs admin rights).

Then start Paint.NET and look under Effects > Text Formations.

To uninstall: use Settings > Apps if you used the installer, otherwise delete MemeText.dll from the Effects folder. To reset to the defaults, delete %APPDATA%\MemeText\settings.json.


SOURCE

Source and issue tracker: https://github.com/mikesimone/paintnet-memetext
Comments and suggestions welcome here or on GitHub.
