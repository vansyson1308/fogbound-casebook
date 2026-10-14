import { strict as assert } from "node:assert";
import { test } from "node:test";
import { deleteDeviceData, listReports, parseVerify, verifyPurchase, type KvLike } from "../src/store.ts";

function memoryKv(): KvLike & { data: Map<string, string> } {
  const data = new Map<string, string>();
  return {
    data,
    async get(k) {
      return data.get(k) ?? null;
    },
    async put(k, v) {
      data.set(k, v);
    },
    async delete(k) {
      data.delete(k);
    },
    async list({ prefix }) {
      return { keys: [...data.keys()].filter((k) => k.startsWith(prefix)).sort().map((name) => ({ name })), list_complete: true };
    },
  };
}

const req = { store: "mock" as const, productId: "pack1_lamplighter", receipt: "r", transactionId: "t1" };

test("rejects malformed verify requests", () => {
  assert.equal(parseVerify({ store: "nokia", productId: "x", transactionId: "t" }), null);
  assert.equal(parseVerify({ store: "apple", productId: "", transactionId: "t" }), null);
  assert.deepEqual(parseVerify({ store: "google", productId: "hints_10", transactionId: "t", receipt: 5 }), { store: "google", productId: "hints_10", receipt: "", transactionId: "t" });
});

test("dev accepts known products and refuses unknown ones", async () => {
  const kv = memoryKv();
  assert.deepEqual(await verifyPurchase(req, { env: "dev" }, kv, "d1"), { valid: true, productId: "pack1_lamplighter" });
  assert.equal((await verifyPurchase({ ...req, productId: "free_money" }, { env: "dev" }, kv, "d1")).reason, "unknown_product");
});

test("production without store credentials keeps the purchase pending", async () => {
  const r = await verifyPurchase({ ...req, store: "apple" }, { env: "prod" }, memoryKv(), "d1");
  assert.deepEqual(r, { valid: false, productId: "pack1_lamplighter", reason: "not_configured" });
});

test("a consumable transaction is honoured for one device only", async () => {
  const kv = memoryKv();
  const hints = { ...req, productId: "hints_10", transactionId: "tx-hints" };
  assert.equal((await verifyPurchase(hints, { env: "dev" }, kv, "d1")).valid, true);
  assert.equal((await verifyPurchase(hints, { env: "dev" }, kv, "d1")).valid, true, "same device may retry");
  assert.equal((await verifyPurchase(hints, { env: "dev" }, kv, "d2")).reason, "replayed");
});

test("exports reports newer than since, oldest first, capped", async () => {
  const kv = memoryKv();
  await kv.put("report:1000:a", JSON.stringify({ reason: "player_report", reply: "one" }));
  await kv.put("report:3000:b", JSON.stringify({ reason: "player_report", reply: "three" }));
  await kv.put("report:2000:c", "{broken");
  await kv.put("log:2500:x", "{}");
  const all = await listReports(kv, 0, 10);
  assert.deepEqual(all.map((r) => r.reply), ["one", "three"]);
  assert.deepEqual((await listReports(kv, 1000, 10)).map((r) => r.at), [3000]);
  assert.equal((await listReports(kv, 0, 1)).length, 1);
});

test("deletes only this device's logs and reports", async () => {
  const kv = memoryKv();
  await kv.put("log:1:devA", "{}");
  await kv.put("log:2:devB", "{}");
  await kv.put("report:3:devA", "{}");
  await kv.put("iap:mock:t1", "devA");
  assert.equal(await deleteDeviceData(kv, "devA"), 2);
  assert.deepEqual([...kv.data.keys()].sort(), ["iap:mock:t1", "log:2:devB"]);
});
