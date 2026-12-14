# Identity applications

Install the .NET 8 SDK. Each MVC application creates its own SQLite database on first launch. Run from this directory in separate terminals.

## Personal notes

    dotnet run --project Notes --urls http://localhost:5101

Register or sign in to open your notes. Create a note, expand Edit note to save changes or delete it. Profile lets you change your display name, email, biography and password. A second account has its own list.

## Blog

    dotnet run --project Blog --urls http://localhost:5102

Anyone can read the feed. Sign in to publish a title and description. The server records the author and UTC publication time. Profile shows your articles and editable account details.
