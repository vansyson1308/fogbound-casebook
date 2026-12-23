/**
 * What the Worker verifies. Only non-consumables are supported. A product that has ever been sold must stay enabled
 * here even after it leaves the shop, or its owners could no longer restore it.
 */
const PRODUCTS: Readonly<Record<string, { enabled: boolean }>> = {
  pack1_lamplighter: { enabled: true },
  seasonal_xmas: { enabled: false },
  decor_gaslight: { enabled: false },
  outfit_scarf: { enabled: false },
  outfit_bowtie: { enabled: false },
  // Consumable: not sold in this release (contract rule 4).
  hints_10: { enabled: false },
};

export const isSupportedProduct = (id: string): boolean => Object.hasOwn(PRODUCTS, id) && PRODUCTS[id].enabled;
