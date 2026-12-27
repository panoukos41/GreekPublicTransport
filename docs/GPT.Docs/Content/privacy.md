---
title: Privacy policy
description: What the Greek Public Transport app does with your data.
uid: privacy
---

Last updated: 24 December 2026

This policy covers the Android app Greek Public Transport (`com.panoukos41.apps.gpt`), developed by Panagiotis Athanasiou.

## Data the app collects

None. The app has no account, no analytics, no advertising and no crash reporting, and it does not use your location. The developer receives no data from the app.

## Data sent to OASA

To show lines, stops, timetables and arrivals, the app asks the OASA telematics service (`telematics.oasa.gr`) over HTTPS. A request holds only the line, route or stop asked for. OASA, like any server, sees the IP address of your phone; its own privacy policy applies to that.

## Data on your phone

The app keeps two files in its private storage, which other apps can not read:

- the bus data from OASA, so lines and timetables open offline;
- your bookmarks and the names you gave them.

If Android backup is on for your phone, Android includes the bookmarks file in your Google backup and in a transfer to a new phone. The bus data is never backed up.

## Deleting your data

- Settings → OASA data → Delete the data removes the bus data.
- Clearing the app's storage in the Android settings, or uninstalling the app, removes everything, bookmarks included.

## Permissions

- Internet: to reach OASA.
- Notifications: declared by the UI library the app is built with; the app does not ask for it or show notifications.

## Links

Links in the app's settings (the source code, the issues, the open-source licences) open in your browser. The sites they open have their own policies.

## Children

The app is not directed at children and collects no data from anyone.

## Changes

Changes to this policy are published on this page, with a new date above.

## Contact

Questions about this policy: open an issue at [github.com/panoukos41/GreekPublicTransport/issues](https://github.com/panoukos41/GreekPublicTransport/issues).
