/**
 * Unity IAP 5 verify requests. RECONSTRUCTED from Unity's receipt documentation and COMMERCE_CONTRACT.md, with redacted
 * values. None of these was captured from a device.
 */
import { BUNDLE, PACK } from "./stores.ts";

export const googleBody = (purchaseToken: string, productId = PACK) => ({
  store: "google",
  productId,
  transactionId: purchaseToken,
  receipt: JSON.stringify({
    Store: "GooglePlay",
    TransactionID: purchaseToken,
    Payload: JSON.stringify({
      json: JSON.stringify({ orderId: "GPA.0000-0000-0000-00000", packageName: BUNDLE, productId, purchaseTime: 1766224800000, purchaseState: 0, purchaseToken, quantity: 1, acknowledged: false }),
      signature: "UkVEQUNURUQ=",
      skuDetails: [],
    }),
  }),
});

export const appleBody = (transactionId: string, productId = PACK) => ({
  store: "apple",
  productId,
  transactionId,
  receipt: JSON.stringify({ Store: "AppleAppStore", TransactionID: transactionId, Payload: "UkVEQUNURUQ=" }),
});
