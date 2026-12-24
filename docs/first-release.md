# Before v0.1.0

What the automated tests cannot prove, because it needs a real mailbox, bank or
phone. Do it on your own accounts and with small amounts. Release `v0.1.0` when
every required line is ticked. A failure becomes an issue, without real data.

## 1. Installation (required)

- [ ] Follow "Run it yourself" in the [README](../README.md) on an empty folder.
- [ ] Sign up. The confirmation email arrives and its link opens the console.
- [ ] Sign out, sign in again, then reset the password from its email.

## 2. A real transfer, detected by email (required)

- [ ] Add your account and turn on detection for its bank.
- [ ] Run the worker once: it exits with code 0 and marks where to start.
- [ ] Create a request for 1 €, open its link on a phone, scan the QR code with
      a banking app: IBAN, amount and reference are filled in.
- [ ] Pay it from another bank. When the bank's email arrives, run the worker:
      the request becomes Paid, once, and stays so if the worker runs again.
- [ ] Repeat without the reference. It becomes Paid or asks you to review it;
      it never marks a different request.
- [ ] In the mailbox, the bank's email is still unread and in its place.

## 3. Bank feed (required if you release with it)

- [ ] Set it up as in [Bank feed](configuration.md#bank-feed).
- [ ] Connect the account from its page in the console: the bank asks for
      consent and brings you back, connected.
- [ ] Receive a small transfer, run `bank-sync` once the bank has booked it: the
      request is Paid, with the bank as evidence. A second read is skipped until
      `Banking__MinSyncInterval` has passed.
- [ ] Disconnect the account: it says so, and is no longer read.

## 4. Phone app (optional)

- [ ] `scripts/mobile.sh ios-device`, with the API listening on the network.
- [ ] Sign in, create a request, share it, see it turn Paid.
- [ ] Look at every screen for clipped or overlapping text.

## 5. Server (required before anyone else uses it)

- [ ] Follow the [deployment guide](../deploy/README.md), in a new installation
      or after copying the existing database off the machine.
- [ ] `systemctl list-timers 'stocash-*'` shows the four jobs, and
      `systemctl --failed` shows none.
- [ ] Restore last night's backup into a throwaway volume and open it.
- [ ] Restart the server: everything comes back by itself.
