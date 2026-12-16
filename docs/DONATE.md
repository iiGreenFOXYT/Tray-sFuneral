# Donations

Tray's Funeral is free and made by one person, Karim Yossry. This page is for the owner: which donation channels work
from Egypt, how to sign up, and which line to change once each account exists. The findings and their sources are in
[research/oss-launch-2026-12.md](research/oss-launch-2026-12.md), section 4 (checked 2026-12-16).

## What works from Egypt

| Channel | Works from Egypt | Fee to you | Set up |
| --- | --- | --- | --- |
| GitHub Sponsors | Yes, Egypt is a supported region | None on sponsorships from personal accounts; up to 6% from organizations | Recommended, first |
| Ko-fi | Yes, through PayPal (Stripe does not serve Egypt) | PayPal's fees, plus any Ko-fi fee for your plan (check https://ko-fi.com when you sign up; not verified here) | Recommended, second |
| Liberapay | Partly, through PayPal only | PayPal's fees | Optional |
| Buy Me a Coffee | No, payouts are Stripe only and Egypt is not on its list | | Skip |
| Open Collective, Patreon | Not confirmed for Egypt | | Skip for now |

`.github/FUNDING.yml` already has `github: [iiGreenFOXYT]`. Nothing else is turned on, and no account address is
written anywhere until the account exists.

## 1. GitHub Sponsors

1. Turn on two-factor authentication for the iiGreenFOXYT account if it is not on: **Settings**, **Password and
   authentication**.
2. Go to https://github.com/sponsors and choose **Get sponsored**, then **Get sponsored** next to iiGreenFOXYT.
3. Fill in the contact details. Choose **bank account** for payouts. The bank account must be in Egypt, the same
   country you live in.
4. Accept the GitHub Sponsors Additional Terms and submit.
5. When GitHub has reviewed the application, open **Your sponsors**, then **Dashboard**:
   - **Profile details**: a short bio and what sponsorships pay for (for example: time to fix bugs, the Microsoft
     Store listing, code signing). Add Tray-sFuneral under **Featured work**.
   - **Sponsor tiers**: optional. One monthly tier and one one-time tier are enough to start.
   - **Stripe Connect account**: follow the prompts. Check your name and date of birth before you submit; they are
     hard to change later.
   - **Overview**, **tax forms**: fill in form W-8BEN (for people who are not US residents).
6. Choose **Request approval**. GitHub says the review takes a few days. The profile then goes live at
   https://github.com/sponsors/iiGreenFOXYT.
7. In the repository, **Settings**, **General**, **Features**: tick **Sponsorships**. The Sponsor button reads
   `.github/FUNDING.yml`, which already names you.
8. In `README.md`, under **Support**, remove the sentence that says the Sponsors profile is being set up, and link
   https://github.com/sponsors/iiGreenFOXYT.

## 2. Ko-fi with PayPal

PayPal first, because Ko-fi pays into it:

1. Open a PayPal account for Egypt at https://www.paypal.com/eg/ and confirm your email address.
2. Link and confirm a Visa credit card (or a US bank account). PayPal Egypt needs one before you can receive money.

Then Ko-fi:

1. Sign up at https://ko-fi.com/ and pick your page name. The page address is `https://ko-fi.com/<name>`.
2. In **Settings**, **Payments**, connect PayPal. Leave Stripe alone; it is not available in Egypt.
3. In `.github/FUNDING.yml`, remove the `# ` in front of `ko_fi:` and replace `YOUR-KO-FI-NAME` with the page name.
4. In `README.md`, under **Support**, turn the commented Ko-fi line into a normal line, with the same name.

## 3. Liberapay (optional)

1. Sign up at https://liberapay.com/ and connect PayPal under **Settings**, **Payment processors**.
2. In `.github/FUNDING.yml`, uncomment `liberapay:` and put in your user name.

## Rules for the donation text

- Never write an address for an account that does not exist yet.
- Say what money pays for in plain words; no countdowns, no guilt, no pop-ups in the app.
- The app itself never asks for money and never opens a donation page. The README and the Sponsor button are enough.
