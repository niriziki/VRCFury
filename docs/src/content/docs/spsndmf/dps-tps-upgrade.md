---
title: DPS / TPS が残っているアバター
sidebar:
  order: 10
---

SPS for NDMF は、アバターに残っている DPS / TPS を自動では SPS に変換しません。ビルドで扱うのは、SPS の Plug / Socket が付いているものだけです。

## Plug / Socket が付いていない DPS / TPS

DPS / TPS のマテリアル・シェーダー・ライト・アニメーションは、そのまま残ります。SPS for NDMF はこれらに何も追加しません。

:::note
SPS2（1.1442.x まで）の SPS for NDMF は、ビルド時に DPS / TPS の部位へ Contact Sender を追加していました。SPS3 では追加しません。
:::

## DPS / TPS の上に付けた Plug / Socket

DPS / TPS の部位に SPS の Plug / Socket を付けている場合は、ビルド時にその設定を読み取って使います。シーン上のアバターは書き換えません。

- **Plug** — Plug のメッシュに DPS / TPS のマテリアルが使われていると、そのマテリアルから位置・向き・長さなどを読み取り、変形をオンにします。Plug のインスペクターには、マテリアルを通常のシェーダーのものに置き換えるよう警告が出ます。
- **Socket** — **Enable Deformation** がオフの Socket の中に DPS のライト（入口と向きを示す 2 つ一組のもの）があると、その位置・向き・種類（Hole / Ring）を読み取り、変形をオンにします。Socket の中にある DPS のライトは、ビルド後のアバターからは取り除かれます。

この動作はオフにできません。

## SPS に置き換える

**Tools → SPSNDMF → SPS → Upgrade DPS to SPS** を使うと、選択中のアバターの DPS / TPS 構成を SPS の Plug / Socket に置き換えられます。古いライト・アニメーターレイヤー・パラメーター・アセットも削除する、シーン上のアバターを実際に書き換える操作です。実行前に変更内容の一覧が表示され、確認してから適用できます。

ほかの人の DPS / TPS とどう反応するかは [以前の方式との互換](/spsndmf/versions/#以前の方式との互換) を参照してください。
