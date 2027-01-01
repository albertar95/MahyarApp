# MVP traceability (owner acceptance, sprint 13)

Source: `Documentations/04-Phase3/2.mvp/MvpScope.txt` (36 use cases). Endpoints are from the frozen contract `Documentations/05-Phase4/2.api/openapi-v1.json`.
Status: **Done** = built, covered by tests, CI green. **Done (no content)** = mechanism built, content must be imported by the owner.

| UC | Name | Endpoint(s) | Status |
|---|---|---|---|
| 01 | Register User | POST /identity/register | Done |
| 02 | Update User Profile | PUT /users/me/profile | Done |
| 03 | Update User Preferences | PUT /users/me/preferences | Done |
| 04 | Login | POST /identity/login, /refresh, /logout | Done |
| 05 | Browse Surahs | GET /quran/surahs | Done |
| 06 | Open Surah | GET /quran/surahs/{n} | Done |
| 07 | Open Verse | GET /quran/surahs/{n}/verses/{v} | Done |
| 08 | Select Translation | GET /translations, /translations/{id}/surahs/{s}[/verses/{v}] | Done (Persian translation imported by owner flow) |
| 09 | Play Recitation | GET /recitations, /recitations/{id}/surahs/{s}/verses/{v} | Done (no content): no audio source registered (OD8) |
| 10 | Copy Verse | GET /verses/{s}/{v}/copy | Done |
| 11 | Share Verse | GET /verses/{s}/{v}/share | Done |
| 12 | Bookmark Verse | POST /study/bookmarks | Done |
| 13 | Remove Bookmark | DELETE /study/bookmarks/{id} | Done |
| 14 | Create Collection | POST,GET /study/collections | Done |
| 15 | Move Bookmark | POST /study/bookmarks/{id}/move | Done |
| 16 | Add Note to Verse | POST,GET /study/notes | Done |
| 17 | Update Note | PUT /study/notes/{id} | Done |
| 18 | Delete Note | DELETE /study/notes/{id} | Done |
| 19 | Highlight Verse | POST,GET /study/highlights, PUT,DELETE /study/highlights/{id} | Done |
| 21 | Create Reading Plan | POST /reading/plans | Done |
| 22 | Update Reading Plan | PUT /reading/plans/{id} | Done |
| 23 | Start Reading Session | POST /reading/sessions | Done |
| 24 | Complete Reading Session | POST /reading/sessions/{id}/complete | Done |
| 25 | View Reading Progress | GET /reading/progress | Done |
| 32 | Keyword Search | GET /search | Done (Full-Text when installed, otherwise prefix fallback) |
| 34 | Search by Topic | none | **Not built**: no topic data exists (F96); MVP / V1+ in scope file, needs an owner decision |
| 36 | View Translation | GET /translations/... | Done |
| 37 | View Tafsir | GET /tafsirs, /tafsirs/{id}/surahs/{s}[/verses/{v}] | Done (no content): Shia tafsir pending written permission |
| 42 | Create Reading Reminder | POST,GET /reminders, PUT,DELETE /reminders/{id}, enable/disable | Done |
| 43 | Deliver Reminder | background service, GET /notifications, /unread-count, POST /notifications/{id}/read | Done (in-app notifications only; no push) |
| 48 | Import Quranic Content | POST /content/quran/import | Done |
| 49 | Publish Translation | POST /content/translations/import, /review, /publish | Done |
| 50 | Publish Tafsir | POST /content/tafsirs/import, /review, /publish | Done (no content) |
| 51 | Review Content | /review on translations, tafsirs, revisions | Done |
| 52 | Update Content | /content/revisions (create, review, apply) | Done (translations and tafsirs only) |
| 53 | Index Quran Content | POST /content/search/rebuild, automatic on publish/apply | Done |

Beyond the MVP list: UC-55 export personal data and UC-56 delete account (`/users/me/exports`, `/users/me/deletion`) are built.

## Open items for the owner before public release
1. UC-34: decide to drop from MVP (record in decisions.md) or supply topic data.
2. Tafsir and recitation content: obtain written permission / an audio source, then import.
3. Re-read the QuranEnc terms of use before release; keep the credits of Tanzil and QuranEnc visible in the client apps.
4. Push notifications are not built (in-app notifications only).
5. Client apps must list their origins in `Cors:AllowedOrigins` if they run in a browser (OD10).
