import { expect, test } from "@playwright/test";

test("release server returns 404 for missing assets and serves client routes", async ({
  request,
}) => {
  const missingAsset = await request.get("/assets/missing-portrait.png");
  expect(missingAsset.status()).toBe(404);

  const clientRoute = await request.get("/draft/preview");
  expect(clientRoute.status()).toBe(200);
  expect(clientRoute.headers()["content-type"]).toContain("text/html");
});
