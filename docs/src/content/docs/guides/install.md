---
title: インストール
sidebar:
  order: 2
---

SPS for NDMF のインストール方法を説明します。

## 前提

SPS for NDMF は **NDMF 環境専用**のパッケージです。Modular Avatarが依存関係として必要です。

必要な VRChat SDK（Avatars）の版は、SPS の世代によって違います（[SPS1・SPS2・SPS3](/spsndmf/versions/)）。

| SPS for NDMF のバージョン | 必要な VRChat SDK |
|---|---|
| 0.1.x（SPS1） | 3.7.6 以降 |
| 1.x のうち 1.1442.x まで（SPS2） | 3.7.6 以降 |
| 1.1551.0 以降（SPS3） | 3.10.6 以降 |

SPS3 だけ新しい SDK が必要なのは、Contact の情報をマテリアルへ渡す VRChat SDK 3.10.6 の機能で Socket の位置を Plug に伝えるためです。SPS3 を入れる前に、プロジェクトの VRChat SDK を 3.10.6 以降に上げておいてください。SPS1・SPS2 を使い続ける場合は、上げる必要はありません。

## VPM で入れる

[SPS for NDMF の VPM リポジトリページ](https://spsndmf.vpm.nrzk.net/) を開き、「**Add to VCC**」ボタンからお使いの VPM 対応マネージャー（VCC / ALCOM など）にリポジトリを追加します。

リポジトリを登録すると、対象の Unity プロジェクトに SPS for NDMF パッケージを追加できるようになります。

## インストーラで入れる

VPM リポジトリを登録する代わりに、[Releases](https://github.com/niriziki/VRCFury/releases) から `net.nrzk.spsndmf-installer.zip` をダウンロード＆解凍して unitypackage 形式のインストーラーをインポートする方法もあります。Unity プロジェクトを開いた状態でこの unitypackage をインポートすると、VPM リポジトリの登録とパッケージの導入がまとめて行われます。

## ベータ版を入れる

SPS3 の SPS for NDMF は、まずベータ版（`1.1551.0-beta.1` のように、バージョンの後ろに `-beta` が付くもの）として公開します。ベータ版は、正式版よりも不具合が残っている可能性があります。

- **VPM で入れる場合**: VCC / ALCOM で、プレリリース版（ベータ版）のパッケージを表示する設定を有効にすると、バージョンの一覧にベータ版が出ます。
- **インストーラで入れる場合**: [Releases](https://github.com/niriziki/VRCFury/releases) で入れたいベータ版を開き、バージョン番号の入ったインストーラー（`net.nrzk.spsndmf-1.1551.0-beta.1-installer.zip` のような名前）を使います。

SPS2 から上げるときに変わる点は [SPS2 から SPS3 へ上げるとき](/spsndmf/upgrade-sps3/) を参照してください。

## パッケージ構成

SPS for NDMF は、役割の異なる4つのパッケージで構成されています。

| パッケージ | 役割 |
|---|---|
| **SPS for NDMF**（`net.nrzk.spsndmf`） | 本体。VRCFury の SPS 機能を NDMF プラグインとして抽出したもの。 |
| **VRCFury Stub**（`net.nrzk.vfstub`） | VRCFury を入れずに、設定済みの VRCFury コンポーネントを（変換前のまま）保持するパッケージ。変換には SPSNDMF Migrator が別途必要です。 |
| **SPSNDMF Migrator**（`net.nrzk.spsndmf-migrator`） | VRCFury / VRCFury Stub と SPS for NDMF の間で、SPS 関連のコンポーネントを相互に変換できるエディタ拡張。（一部のコンポーネントは片方向にしか変換できません。詳しくは [SPSNDMF Migrator](/migrator/overview/#変換対象) を参照してください。） |
| **Contacts Play Mode Fixes**（`net.nrzk.contacts-playmode-fixes`） | Unity のプレイモードで Contact が正しく働くようにするエディタ拡張。SPS3 の SPS for NDMF（1.1551.0 以降）を入れると一緒に入ります。SPS1・SPS2 の SPS for NDMF には付いてきません。 |

:::caution
VRCFury Stub は **VRCFuryと同時にインストールすることはできません。** インストールする時はVRCFuryをアンインストールしてから！
:::

それぞれの詳細は [SPS for NDMF（本体）](/spsndmf/overview/)・[VRCFury Stub](/vfstub/overview/)・[SPSNDMF Migrator](/migrator/overview/)・[Contacts Play Mode Fixes](/contacts-playmode-fixes/overview/) の各ページを参照してください。

## どれを入れるか

- **新規にアバターを組む場合**:
  - SPS for NDMF（`net.nrzk.spsndmf`）
- **VRCFury の SPS 機能を使った既存ギミックがある場合**:
  - SPS for NDMF
  - VRCFury Stub（**インストールする時はVRCFuryをアンインストールしてから！**）
  - SPSNDMF Migrator

3つを組み合わせた移行手順の詳細は [移行の流れ](/migrator/migration-flow/) を参照してください。

インストールが終わったら、[クイックスタート](/guides/quickstart/) に進んでください。
