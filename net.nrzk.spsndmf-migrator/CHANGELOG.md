# Changelog

All notable changes to **SPSNDMF Migrator** (`net.nrzk.spsndmf-migrator`) are documented here.

**SPSNDMF Migrator** の主な変更点を記録します。各項目は英語・日本語を併記しています。

Only versions that have a published release are listed.

公開リリースのあるバージョンのみを掲載しています。

## [1.0.2] - 2026-12-24
### Fixed / 修正
- Fixed an SPS Socket losing its light offset and guided path tangents when it is converted from an older VRCFury that stores them in world units. The converted socket was treated as already up to date, so the old values were ignored.

  ライトのオフセットやガイドパスの接線をワールド単位で保存する古い VRCFury から SPS Socket を変換すると、それらの値が失われる問題を修正しました。変換後の Socket が最新の形式として扱われ、古い値が無視されていました。

## [1.0.1] - 2026-09-24
### Fixed / 修正
- Fixed the **Enable SPS** action losing its plug when plugs and sockets are converted between VRCFury and SPS for NDMF. The reference now follows the converted plug in both directions, including on the build-time conversion of VRCFury Stub components. A plug outside the conversion is still listed as a warning in the Migrator window's result.

  Plug / Socket を VRCFury と SPS for NDMF の間で変換すると、**Enable SPS** アクションの対象 Plug が失われていた問題を修正しました。参照は変換後の Plug に両方向で追従し、VRCFury Stub コンポーネントのビルド時変換でも同様です。同じ変換に含まれない Plug を指している場合は、これまでどおり Migrator ウィンドウの結果に警告として表示します。

## [1.0.0] - 2026-08-06
### Changed / 変更
- First stable release. This package keeps its own version numbering, while SPS for NDMF and VRCFury Stub now follow the version of the VRCFury release they are built from. Nothing changed since 0.2.0-beta.13.

  最初の安定版リリースです。本パッケージは独自のバージョン番号を継続します（SPS for NDMF と VRCFury Stub は、もとにした VRCFury のバージョンに合わせる方式に変わりました）。0.2.0-beta.13 からの変更はありません。

## [0.2.0-beta.13] - 2026-08-04
### Changed / 変更
- Version bump to keep the release line aligned with the other SPSNDMF packages. No functional changes.

  他の SPSNDMF パッケージとバージョンを揃えるためのリリースです。機能変更はありません。

## [0.2.0-beta.12] - 2026-08-04
### Changed / 変更
- Version bump to keep the release line aligned with the other SPSNDMF packages (updated to the VRCFury 1.1408.0 based SPS for NDMF). No functional changes.

  他の SPSNDMF パッケージ（VRCFury 1.1408.0 ベースの SPS for NDMF）とバージョンを揃えるためのリリースです。機能変更はありません。

## [0.2.0-beta.11] - 2026-07-25
### Changed / 変更
- Version bump to keep the release line aligned with the other SPSNDMF packages (updated to the VRCFury 1.1384.0 based SPS for NDMF). No functional changes.

  他の SPSNDMF パッケージ（VRCFury 1.1384.0 ベースの SPS for NDMF）とバージョンを揃えるためのリリースです。機能変更はありません。

## [0.2.0-beta.8] - 2026-07-19
### Changed / 変更
- Manual migration now converts VRCFury SPS Options to and from the new **SPS Menus** component (bidirectional). A menu parent path such as `Body/SPS` cannot be carried over automatically; a warning asks you to place the SPS Menus object under the desired MA Menu Item instead. Build-time automatic migration in VRCFury Stub environments is unchanged (menu path is preserved as before).

  手動変換で、VRCFury の SPS Options を新しい **SPS Menus** コンポーネントと相互に変換するようになりました（双方向）。`身体/SPS` のような親パスは自動では引き継げないため、SPS Menus オブジェクトを目的の MA Menu Item の下に配置するよう警告でご案内します。VRCFury Stub 環境でのビルド時自動変換は従来どおりです（メニューパスは保持されます）。

## [0.2.0-beta.7] - 2026-07-11
### Added / 追加
- Online documentation site published at https://spsndmf.nrzk.net (`documentationUrl`).

  オンラインドキュメントサイト https://spsndmf.nrzk.net を公開（`documentationUrl`）。
### Changed / 変更
- `changelogUrl` now links to the online changelog on the documentation site.

  `changelogUrl` をドキュメントサイト上のオンライン更新履歴に変更。

## [0.2.0-beta.6] - 2026-07-11
### Added / 追加
- Bundled changelog: a bilingual (English / Japanese) `CHANGELOG.md` is now shipped with the package and linked from `changelogUrl`.

  同梱CHANGELOG: 日英併記の `CHANGELOG.md` をパッケージに同梱し、`changelogUrl` からリンク。
### Fixed / 修正
- `licensesUrl` now points to the actual repository (was a dead link).

  `licensesUrl` を実在するリポジトリへ修正（従来はリンク切れ）。

## [0.2.0-beta.5] - 2026-07-11
### Changed / 変更
- Version bump to keep the release line aligned with the other SPSNDMF packages. No functional changes.

  他の SPSNDMF パッケージとリリースラインを揃えるためのバージョン更新。機能変更なし。

## [0.2.0-beta.4] - 2026-07-08
### Added / 追加
- Build-time stub→SPSNDMF migration NDMF plugin (merged into the 0.2 line): VRCFury Stub components are converted to SPSNDMF automatically during the avatar build.

  ビルド時 スタブ→SPSNDMF 変換 NDMF プラグイン（0.2 系へ統合）。アバタービルド時に VRCFury Stub コンポーネントを SPSNDMF へ自動変換。

## [0.2.0-beta.3] - 2026-07-07
### Changed / 変更
- Baseline of the 0.2 (SPS2) release line. Carries the missing-`.meta` fixes and canonical `.meta` formatting from the 0.1 line.

  0.2 系（SPS2）リリースラインの基点。0.1 系からの `.meta` 欠落修正と `.meta` 標準形式化を引き継ぎ。

## [0.1.0-beta.4] - 2026-07-08
### Added / 追加
- Build-time stub→SPSNDMF migration NDMF plugin: VRCFury Stub components are converted to SPSNDMF automatically during the avatar build.

  ビルド時 スタブ→SPSNDMF 変換 NDMF プラグイン。アバタービルド時に VRCFury Stub コンポーネントを SPSNDMF へ自動変換。

## [0.1.0-beta.3] - 2026-07-07
### Fixed / 修正
- Add the missing `.meta` files for all package contents, and match Unity's canonical `.meta` format.

  パッケージ内全ファイルの欠落していた `.meta` を追加し、Unity 標準の `.meta` 形式に一致させた。

## [0.0.1-beta.0] - 2026-04-19
### Added / 追加
- Initial release. Convert SPS components between VRCFury, SPSNDMF, Modular Avatar, and VRChat Contacts.

  初回リリース。SPS コンポーネントを VRCFury・SPSNDMF・Modular Avatar・VRChat Contacts 間で相互変換。
