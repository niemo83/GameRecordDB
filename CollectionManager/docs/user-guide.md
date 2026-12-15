# User guide

## Open the collection

For the local IIS installation, open [http://127.0.0.1:8085](http://127.0.0.1:8085). The site is bound to this computer only.

For a development run, follow the developer guide's local setup instructions. The app opens on the Games view.

## Games

- Use **All games** or a console chip (NES, SNES, Mega Drive, and others) to view a shelf.
- Select **Add a game**, enter the name and console, then optionally add year, genre, and publisher.
- Select **Edit** to update a game's details or **Remove** to delete it after confirmation.
- The all-games view includes the console associated with each game.

## Records

- Select **Vinyl records** in the left navigation to see the album collection.
- Select **Add a record** to enter artist, album, genre, year, artist/album notes, and an optional cover-image URL.
- Choose **Album info** on a card to read the saved notes and see the cover.
- Select **Edit** to change an entry or **Remove** to delete it after confirmation.

The cover is loaded from the supplied image URL in your browser; the app does not upload or store image files. Use a URL from a source you trust.

## Data and access

Collection data is kept in SQL Server. Removing an entry deletes it from the database; it is not recoverable through the app. Back up the SQL Server database before making major changes.

This POC has no sign-in or user accounts. Keep the site on localhost. Do not bind it to a network interface or expose it to the internet.
