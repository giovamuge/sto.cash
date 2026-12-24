# Contributing

sto.cash is experimental and maintained by one person. Bug reports are the most
useful contribution, above all about a bank email it did not understand.

## Reporting a problem

Open an [issue](https://github.com/giovamuge/sto.cash/issues/new/choose).

**Never paste a real bank email.** Replace names, IBANs, amounts and references
with invented ones, and keep the wording and the layout: those are what the
parser reads. Report a vulnerability privately instead, as
[SECURITY.md](SECURITY.md) explains.

## Changing the code

1. For anything larger than a small fix, open an issue first, so we agree on it
   before you spend the time.
2. Read [CLAUDE.md](CLAUDE.md), the rules every change follows, and
   [Development](docs/development.md) to run the project.
3. Branch from `main`, and add a test for the behaviour you change.
4. Run the checks. There is no hosted CI, so this is what counts:

   ```bash
   scripts/check.sh          # tests, formatting, model check
   scripts/check.sh --full   # also the browser tests and the Docker images
   ```

5. Open a pull request against `main`.

Some things are out of scope on purpose: moving or holding money, reading a
mailbox beyond the bank's notifications, and settling a payment on a guess.
[Product](docs/PRODUCT.md) explains why.

## Licence

The project is source-available under the [Functional Source License](LICENSE.md),
and contributions are accepted under the same terms.
