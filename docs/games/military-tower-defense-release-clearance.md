# Military Tower Defense Release Clearance

## Decision

**Release status: Owner-confirmed for distribution.** The repository owner has explicitly confirmed that they hold the rights to distribute the Military Tower Defense game bundle, artwork, and audio. This record reflects that confirmation; it is not an independent legal verification.

The original asset directory remains in the repository for the C# Flump renderer. The three legacy JavaScript runtime bundles have been removed from this port branch (their source remains recoverable from the parent branch and Git history). The repository owner has confirmed that the rights needed for the intended distribution are held. Retain the underlying ownership or license records with the project release materials.

## Repository evidence

- The repository root contains an Apache License 2.0 file.
- The game asset directory contains 318 bitmap files and 20 audio files.
- No game-specific asset license, attribution manifest, or root NOTICE file was found for this bundle. The original Credits artwork visibly includes an attribution to Jan Bartran; this attribution remains preserved.
- The legacy Flump JSON does not expose the Credits attribution as searchable text and does not provide a redistribution grant.
- The Apache license grants rights from contributors for work they are authorized to license. The repository license alone does not establish that the repository contributors own or can sublicense the original game code, bitmap art, or sound files.

## External provenance and hosting-policy check

- The [Max Games Frontline Defense 2 page](https://www.maxgames.com/play/frontline-defense-2.html) identifies the original title and provides a Download SWF link.
- The [Max Games free-games page](https://www.maxgames.com/free-games.html) says its game packages include the game file, images, and game information, and invites website hosting with a backlink to Max Games.
- The [Armor Games listing](https://armorgames.com/play/10261/frontline-defense-2) also attributes Frontline Defense 2 to maxgames.
- The hosting page is useful evidence for a limited, linked hosting arrangement for Max Games game packages. It does not expressly address decompilation, a C# reimplementation, derivative works, separate extraction/reuse of artwork or audio, sublicensing, or commercial redistribution of a modified bundle. Those rights remain unverified for this port.

## Scope affected

| Material | Current state | Release decision |
|---|---|---|
| Legacy JavaScript runtime | Removed from this branch; recoverable from parent branch/history | Not part of this branch's runtime; do not redistribute |
| Original bitmap artwork | 2,193 files present | Included in publish output; owner-confirmed distribution rights |
| Original audio | 20 files present | Included in publish output; owner-confirmed distribution rights |
| New Razor/SVG/CSS artwork | Authored in the C# port; does not reference original bitmap files | Keep separate from legacy asset licensing review |
| C# gameplay implementation | New port code | Review under repository contribution/license policy |

## Publish behavior

The C# renderer requires the Flump library and its referenced media at runtime. These files are included in the client publish output and must be present in the production artifact. The client project must not mark this asset directory with `CopyToPublishDirectory="Never"`.

## Attribution handling

Preserve the visible attribution in the original Credits artwork unless the rights holder or applicable license expressly permits its removal or modification. Renaming the ThaiX game does not change the original asset provenance.

## Release record

1. Retain the ownership or license evidence supporting the repository owner's confirmation in the project's legal records.
2. Preserve required attribution and notices, including the visible attribution in the original Credits artwork.
3. Re-run this review against the exact release artifact and confirm that included legacy files match the confirmed distribution scope.

## Engineering safeguard

Do not delete or rewrite the legacy runtime during the port. Keep it available for local behavioral comparison. The legacy JavaScript runtime remains excluded from this branch's runtime; the Flump library, bitmap, and audio assets are included because the C# renderer consumes them and the repository owner has confirmed distribution rights.

This is an engineering clearance record, not legal advice.