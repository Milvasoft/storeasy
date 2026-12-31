# Own store

**My store** is an app store of your own for Android: a page with your apps that people open on their phone to download an
APK, without Google Play. It suits apps for a customer, a team or testers, and apps you do not want in a public store.

It is for Android only. iPhones do not install apps from a web page; use TestFlight or the App Store there.

## Setting it up

1. Open **My store** and create the store (owner only): its address, name and description. The store lives at
   `/store/<address>` on your storeasy. While it is closed only members of the organization can open it.
2. **Add app** (Edit content permission): an app storeasy already knows, or a new one that is in no other store. Write its
   page: name, summary, description, icon and up to 8 screenshots.
3. Upload the APK through the [package intake](ci-intake.md), in the app's page, from CI, the CLI or MCP. An app bundle
   (AAB) cannot be installed on a phone; build an APK.
4. **Publish** it (Release to production permission). People get it from that moment; there is no review.

On a server for many customers (`MultiTenant`) only the organizations listed in `Storeasy:Storefront:Organizations` may
create a store, so that nobody spreads harmful files from your address ([self-host.md](self-host.md)).

## Who sees an app

| Visibility | On the store page | Who can download |
|---|---|---|
| Public | Listed | Everyone who opens the store |
| Link | Not listed | Everyone with the app's link. The link holds a key; renewing it stops the old link |
| Members | Listed for members | Signed in members of the organization |

A visitor who may not see an app gets "not found", the same as for an app that does not exist. A link can be passed on:
use Members for what must stay inside.

## What people see

The store page lists the apps. An app's page has its icon, description, screenshots, version, size, the oldest Android
version it runs on, release notes and **Download**. On a computer it shows a QR code to open the page on a phone, on an
iPhone it says that the app is for Android.

The first time, Android asks to allow installing apps from the browser. The page explains the steps.

## Releases

Before a package is published storeasy checks that a phone can install it over the release before:

- the package name is the one already published,
- the version code is higher than every published release,
- the APK is signed, and with the same certificate. After a key rotation (APK signature scheme 3) the old certificate in
  the rotation history is accepted.

storeasy reads and compares the certificates; it does not verify the signature of the file. Android does that on the phone
and refuses a changed file.

**Offer this version** puts an earlier release back on the page. It reaches new installs only: Android does not install a lower
version over a higher one. To take a bad release back from phones, publish the old code with a higher version code.

A published package is kept as long as its release is in the store, whatever the retention of the intake is. Removing the
release gives it back to the retention.

## Downloads

Each press of **Download** is counted per app, version and day, without any data about the visitor. A download that was
started and cancelled counts too. The numbers are on **My store** and, as app downloads, on [Marketing](marketing.md).

## Limits to know

- **Updates are not automatic.** People see a new release when they open the page again.
- **Google's developer verification.** Google is introducing a rule that certified Android phones install only apps whose
  developer has verified their identity, also outside Google Play. It starts on 30 September 2026 in Brazil, Indonesia,
  Singapore and Thailand and spreads to other countries from 2027. Register your package names in the
  [Android developer console](https://developer.android.com/developer-verification) before it reaches your users; a
  Google Play developer account counts. For small circles Google announced a free account limited to 20 devices, and a
  longer "advanced" way for people who install unverified apps on purpose. The rule is Google's and may change: check the
  page above.

The same actions are available over [MCP](mcp.md) with the `own_store_*` tools and over the [API](api.md).
