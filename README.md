# Password Manager WinForms

Desktop password manager built with C# WinForms and the built-in `System.Security.Cryptography` library.

## How to Run

```powershell
dotnet run
```

Register a user first. The master password must be at least 8 characters. After registration, log in with that user.

## Implemented Features

- User registration and login.
- User credentials are stored in `Data/users.csv` using PBKDF2 with SHA-256, a random salt, and fixed-time comparison.
- Each user has a separate vault file named `Data/<username>.csv.aes`.
- On login, the user vault is decrypted to `Data/<username>.csv`.
- On logout or app close, the CSV vault is encrypted with AES-GCM and the plaintext CSV file is deleted.
- Each password entry contains title, encrypted password, URL/application name, and notes.
- Password values are encrypted with AES-GCM before being written to the CSV.
- Search by title shows title, URL, and notes, but not the password.
- Existing entries can be updated and their password is re-encrypted.
- Entries can be deleted from the CSV.
- Random password generator.
- Secure reveal button.
- Copy password to clipboard without displaying it in the table.

## Data Format

The decrypted vault CSV uses these columns:

```text
Title,EncryptedPassword,URL,Notes
```

Encrypted password values are stored as Base64 so they are safe in a text CSV file.

## Defence Notes

- PBKDF2 is used for login because passwords should not be stored directly. The app stores only a salt and derived hash.
- AES-GCM is used for passwords and the whole vault file. GCM provides encryption and tamper detection.
- Every encryption uses a random nonce, so encrypting the same password twice creates different ciphertext.
- Each user has a separate vault salt and a separate vault file.
- The plaintext vault CSV exists only while the user is logged in. It is encrypted and removed when the user logs out or closes the app.
- The password table deliberately does not show passwords. The user must reveal or copy a selected password.
