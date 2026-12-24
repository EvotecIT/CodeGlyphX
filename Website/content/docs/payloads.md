---
title: Payload Helpers - CodeGlyphX
description: Payload helpers for WiFi, vCards, OTP, and more.
slug: payloads
collection: docs
layout: docs
---

{{< edit-link >}}

# Payload Helpers

CodeGlyphX includes built-in helpers for generating QR codes with structured payloads that mobile devices can interpret.


{{< cgx-figure id="payloads" caption="Each helper's output and the exact string CodeGlyphX decodes from it, which is what a phone camera receives." >}}

## WiFi Configuration

```csharp
using CodeGlyphX;
using CodeGlyphX.Payloads;

// WPA/WPA2 network
QR.Save(QrPayloads.Wifi("NetworkName", "Password123"), "wifi.png");

// Open network (no password)
QR.Save(QrPayloads.Wifi("PublicNetwork", "", "nopass"), "wifi-open.png");
```

## Contact Cards

```csharp
// vCard format (widely supported)
QR.Save(QrPayloads.Contact(
    QrContactOutputType.VCard3,
    firstname: "Przemyslaw",
    lastname: "Klys",
    email: "contact@evotec.pl",
    phone: "+48123456789",
    website: "https://evotec.xyz",
    org: "Evotec Services"
), "contact.png");
```

## OTP / 2FA

```csharp
// TOTP (Time-based One-Time Password)
QR.Save(QrPayloads.OneTimePassword(
    OtpAuthType.Totp,
    secretBase32: "JBSWY3DPEHPK3PXP",
    label: "user@example.com",
    issuer: "MyApp"
), "totp.png");
```

## SEPA Girocode

```csharp
QR.Save(QrPayloads.Girocode(
    iban: "DE89370400440532013000",
    bic: "COBADEFFXXX",
    name: "Evotec Services",
    amount: 99.99m,
    remittanceInformation: "Invoice-2024-001"
), "sepa.png");
```

## Cryptocurrency payments

```csharp
QR.Save(QrPayloads.BitcoinLike(
    QrBitcoinLikeType.Bitcoin,
    address: "bc1qxy2kgdygjrsqtzq2n0yrf2493p83kkfjhx0wlh",
    amount: 0.015,
    label: "Donation"
), "bitcoin.png");

// Pass Monero amounts as decimal to keep all twelve decimal places
QR.Save(QrPayloads.Monero(moneroAddress, 1.25m, recipientName: "Example"), "monero.png");

// Nano (XNO) amounts are integers in raw units: 1 XNO = 10^30 raw
QR.Save(QrPayloads.Nano(nanoAddress, BigInteger.Pow(10, 30), label: "Example"), "nano.png");
```

Addresses are not validated, so check them before publishing a code. The exception is `QrPayloads.Nano`, which checks the address format and its checksum.

Additional helpers include PayPal.Me, UPI, BezahlCode variants, Swiss QR Bill, Slovenian UPN, Russia payment order, crypto URIs, and social/app store links. See the API reference for the full list.

Auto-detect helper: `QrPayloads.Detect("...")` builds the best-known payload for mixed inputs.
