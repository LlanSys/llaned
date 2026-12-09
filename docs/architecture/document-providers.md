# Document providers

Which tool does each document job, and how to switch to Iron Software's. Everything works with the settings empty and
needs no Iron key.

| Job | Setting | Empty means | Iron option |
|---|---|---|---|
| Excel files | `Documents:Excel:Provider` | `OpenXml` | `IronXL` |
| Marksheet, transcript and consolidated PDFs | `Documents:Pdf:Provider` | `QuestPdf` | `IronPdf` |
| Opening scripts: page images and text | `Documents:PdfRead:Provider` | `Pdfium` (with PdfPig) | `IronPdf` |
| Reading booklet QR codes | `Documents:QrRead:Provider` | `ZXing` | `IronQr` |
| ZIP downloads | `Documents:Zip:Provider` | `BuiltIn` (System.IO.Compression) | `IronZip` |
| Recognising handwriting | `Intake:Extraction:Provider` ([intake.md](intake.md)) | `Auto` | `IronOcr` |

## Switching to an Iron tool

1. Put the key in `Documents:Iron:LicenseKey`, from user-secrets or a secret store. If it is empty,
   `Intake:Extraction:IronOcr:LicenseKey` is used.
2. For `IronPdf` or `IronQr`, build with them: `-p:IncludeIronTools=true`, or `--build-arg INCLUDE_IRON_TOOLS=true` for the
   API image. `IronXL` and `IronZip` are always in the build.
3. Set the provider and restart.

The API does not start with an unknown tool, an Iron tool without a valid key, or one that is not in the build. The error
names the setting.

For the local containers, set these in `ops/local/.env`: `APP_IRON_LICENSE_KEY`, `APP_INCLUDE_IRON_TOOLS`,
`APP_EXCEL_PROVIDER`, `APP_PDF_PROVIDER`, `APP_PDF_READ_PROVIDER`, `APP_QR_READ_PROVIDER` and `APP_ZIP_PROVIDER`.

## What the Iron tools cost

Measured in a Linux container on a development PC, December 2026.

| Tool | Cost |
|---|---|
| IronXL | Small. It treats text like `=1+1` as a formula, so the adapter puts an apostrophe in front. |
| IronZIP | Small. It adds only files on disk, so marksheets pass through a temporary folder, deleted afterwards. |
| IronPDF | Chromium and its system libraries in the image. About 7 seconds for the first PDF, then 0.1. |
| IronQR | About 700 MB more memory and 2 seconds to read a page. |

With IronPDF, IronQR and IronOCR all on, a two-page booklet took about two and a half minutes to read.

`ZXing` needs none of that, so keep it unless a real scan fails to read.

## Not switchable

- **Finding pages written on digitally** stays on PdfPig, so that their printed questions are never taken for answers.
- **Exam booklets** stay on QuestPDF: script reading depends on their exact layout.
- **Printing booklet QR codes** stays on QRCoder: IronQR took 42 seconds for five students, past the web app's time limit.
- **The sign-in QR code** stays on QRCoder: the web app makes it, not the API.
- **IronPrint** is not used: it does not list Linux support.

## Tests

Tests that need a real key run only when `LLANED_IRON_LICENSE_KEY` is set, and are skipped otherwise. Never commit a key.
