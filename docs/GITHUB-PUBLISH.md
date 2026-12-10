<!-- ═══════════════════════════════════════════════════════════════
     File        : GITHUB-PUBLISH.md (.md)
     Description : Step-by-step checklist to publish this release and make it findable.
     Author      : DeZ4p
     Telegram    : https://t.me/DeZ4p
     GitHub      : https://github.com/DeZ4p
     Email       : babak.inj3ct0r@gmail.com
     ═══════════════════════════════════════════════════════════════ -->

# Publishing v1.0.0 and making it findable

## 1. Create the repository

```bash
cd GtaVPlayApp
git init -b main
git add -A
git commit -m "feat: v1.0.0 — GTA V Error Code 0 launcher"
git remote add origin https://github.com/DeZ4p/GtaVPlayApp.git
git push -u origin main
```

Then in **Settings → General**:

- Description: copy the line from `docs/SEO-KEYWORDS.md` (§1)
- Topics: copy the list from §2
- ✅ Issues, ✅ Discussions (optional), ✅ Wiki (off is fine)

## 2. Publish the release

1. **Releases → Draft a new release**
2. Tag: `v1.0.0` · Target: `main` · Title: `v1.0.0 — GTA V Error Code 0 fix for Windows`
3. Body: paste §4 of `docs/SEO-KEYWORDS.md`
4. Upload these three assets (built by the commands in the README):
   - `installer/GtaVPlayApp-Setup-1.0.0.exe`
   - `GtaVPlayApp-v1.0.0-portable.zip`
   - `GtaVPlayApp-v1.0.0-source.zip`
5. ✅ Set as the latest release → **Publish release**

## 3. Help the search engines (5 minutes, big payoff)

- **Pin an issue** titled exactly like the thing people search:
  `GTA V Error Code 0 — fix (Windows 10/11)` with a 3-line answer and the download link.
  GitHub ranks pinned issues high, and it captures "error code 0" searches inside GitHub itself.
- **Add the README badge links** (already in the README) so the assets page is one click away.
- Post the release link where the questions appear (Reddit r/GTAV modding threads, forums,
  Telegram groups) — the URL contains both `gtavplayapp` and the release tag.

## 4. Keep the ranking

- Answer every new issue within a day; closed issues with the error text in the title are indexed.
- Add a `docs/` page whenever a new error variant appears (the file already exists as a pattern).
- Tag each release with the same keywords in the title, e.g. `v1.0.1 — fixes game closing after splash`.
