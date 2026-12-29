# Store listing text

Copy each file's contents straight into the console field named below. Nothing here is generated; edit the files.

| File | Goes in | Limit | Now | Format |
|---|---|---|---|---|
| `play-short-description.txt` | Google Play ▸ Short description | 80 | 72 | Plain text |
| `play-full-description.html` | Google Play ▸ Full description | 4000 | ~1,750 | Basic HTML (`<b>`, `<i>`) |
| `appstore-description.txt` | App Store Connect ▸ Description | 4000 | ~1,580 | Plain text only |
| `appstore-fields.txt` | App Store Connect ▸ Name, Subtitle, Promotional text, Keywords | 30 / 30 / 170 / 100 | all within | Plain text only |

- **Google Play:** keep to `<b>`, `<i>`, `<u>` and plain line breaks. Line breaks in the text box are kept as
  they are, so the file uses real newlines and no `<br>` tags, which would double the spacing. Anything beyond
  those few tags may show as literal text, so preview the listing before publishing.
- **App Store:** it does not render HTML. Tags show as literal text, so use the `.txt` file. Bullets are the
  `•` character. Keywords are comma separated, with no spaces, and the name and subtitle are indexed too, so
  do not repeat their words in the keywords.
- Re-check lengths after any edit: `python3 -c "print(len(open('FILE',encoding='utf-8').read().strip()))"`.
- The text mentions no price or premium tier. If the full version unlocks features, say so in the
  description (both stores expect it), and make the in-app purchase details match.
- The disclaimer line at the end ("not financial advice") matches the in-app notice. Keep it.
- `play-console-notes.txt` and `app-regulatory-user-prompt.txt` are the Play Console declaration answers and graphic wording. Keep the Data safety answers in step with the in-app Privacy Policy.
- `video-script.txt` is the voice-over and caption script for the promo video (scenes live in `Resources/Images/Screenshots/make_promo_video.py`).
- `legal-compliance-review.txt` is the Australia / EU / US compliance review, what was changed, and what you must still verify.
