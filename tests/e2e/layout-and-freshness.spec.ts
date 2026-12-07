import { expect, test } from "@playwright/test";
import { existsSync, readdirSync, readFileSync, statSync } from "node:fs";
import { join, resolve } from "node:path";
import { DraftArenaPage } from "../../pages/DraftArenaPage";

const PUBLISH_WWWROOT = resolve("artifacts/publish/wwwroot");
const CLOUDFLARE_MAX_FILE_BYTES = 25 * 1024 * 1024;
const CLOUDFLARE_MAX_FILE_COUNT = 20_000;

function collectFiles(dir: string): { path: string; size: number }[] {
  const results: { path: string; size: number }[] = [];
  for (const entry of readdirSync(dir, { withFileTypes: true })) {
    const fullPath = join(dir, entry.name);
    if (entry.isDirectory()) {
      results.push(...collectFiles(fullPath));
    } else if (entry.isFile()) {
      results.push({ path: fullPath, size: statSync(fullPath).size });
    }
  }
  return results;
}

test.describe("Layout, snapshot freshness & cache-busting", () => {
  test("fetches manifest.json with no-cache and requests payloads with ?v=<snapshotHash>", async ({
    page,
  }) => {
    const manifest = JSON.parse(
      readFileSync(join(PUBLISH_WWWROOT, "data", "manifest.json"), "utf8"),
    ) as {
      patch: string;
      statsWindow: string;
      snapshotHash: string;
      heroesFile: string;
      matchupsFile: string;
    };

    const manifestRequests: { url: string; cacheControl: string | undefined }[] = [];
    const payloadUrls: string[] = [];

    page.on("request", (req) => {
      const url = req.url();
      if (url.includes("/data/manifest.json")) {
        manifestRequests.push({ url, cacheControl: req.headers()["cache-control"] });
      } else if (url.includes("/data/") && url.includes(".json")) {
        payloadUrls.push(url);
      }
    });

    const arena = new DraftArenaPage(page);
    await arena.goto();

    expect(manifestRequests.length).toBeGreaterThanOrEqual(1);
    expect(manifestRequests[0]?.cacheControl).toContain("no-cache");

    expect(payloadUrls).toContainEqual(
      expect.stringContaining(`/data/${manifest.heroesFile}?v=${manifest.snapshotHash}`),
    );
    expect(payloadUrls).toContainEqual(
      expect.stringContaining(`/data/${manifest.matchupsFile}?v=${manifest.snapshotHash}`),
    );

    await expect(arena.patchBadge).toContainText(`Patch ${manifest.patch}`);
    if (manifest.statsWindow.toLowerCase() === "trailing-14d-fallback") {
      await expect(arena.earlyMetaBadge).toBeVisible();
    } else {
      await expect(arena.earlyMetaBadge).toHaveCount(0);
    }
  });

  test("displays Early meta (14d fallback) badge for trailing-14d-fallback manifest and keeps desktop layout clean", async ({
    page,
  }) => {
    const fallbackHash = "fallback1234";
    const requestedUrls: string[] = [];

    await page.route("**/data/manifest.json", async (route) => {
      await route.fulfill({
        status: 200,
        contentType: "application/json",
        body: JSON.stringify({
          schemaVersion: 1,
          patch: "7.43a",
          patchTimestamp: 1765000000,
          statsWindow: "trailing-14d-fallback",
          sampleSize: 18420,
          generatedAt: "2026-12-06T00:00:00Z",
          snapshotHash: fallbackHash,
          heroesFile: "meta-snapshot.json",
          matchupsFile: "matchups-snapshot.json",
          assetCount: 0,
          assets: {},
        }),
      });
    });

    page.on("request", (req) => {
      if (req.url().includes("/data/")) {
        requestedUrls.push(req.url());
      }
    });

    await page.setViewportSize({ width: 1280, height: 800 });
    const arena = new DraftArenaPage(page);
    await arena.goto();

    await expect(arena.patchBadge).toContainText("Patch 7.43a");
    await expect(arena.earlyMetaBadge).toBeVisible();
    await expect(arena.earlyMetaBadge).toHaveText("Early meta (14d fallback)");
    await expect(arena.statsWindow).toContainText("trailing-14d-fallback");

    expect(requestedUrls).toContainEqual(
      expect.stringContaining(`/data/meta-snapshot.json?v=${fallbackHash}`),
    );
    expect(requestedUrls).toContainEqual(
      expect.stringContaining(`/data/matchups-snapshot.json?v=${fallbackHash}`),
    );

    const overflow = await page.evaluate(() => ({
      scrollWidth: document.documentElement.scrollWidth,
      innerWidth: window.innerWidth,
    }));
    expect(overflow.scrollWidth).toBeLessThanOrEqual(overflow.innerWidth);

    const topPickBox = await arena.topPick.boundingBox();
    expect(topPickBox).not.toBeNull();
    expect(topPickBox!.y + topPickBox!.height).toBeLessThanOrEqual(800);
  });

  test("hides Early meta (14d fallback) badge when statsWindow is settled patch", async ({
    page,
  }) => {
    const settledHash = "settled56789";
    const requestedUrls: string[] = [];

    await page.route("**/data/manifest.json", async (route) => {
      await route.fulfill({
        status: 200,
        contentType: "application/json",
        body: JSON.stringify({
          schemaVersion: 1,
          patch: "7.43a",
          patchTimestamp: 1765000000,
          statsWindow: "patch",
          sampleSize: 92400,
          generatedAt: "2026-12-07T00:00:00Z",
          snapshotHash: settledHash,
          heroesFile: "meta-snapshot.json",
          matchupsFile: "matchups-snapshot.json",
          assetCount: 0,
          assets: {},
        }),
      });
    });

    page.on("request", (req) => {
      if (req.url().includes("/data/")) {
        requestedUrls.push(req.url());
      }
    });

    const arena = new DraftArenaPage(page);
    await arena.goto();

    await expect(arena.patchBadge).toContainText("Patch 7.43a");
    await expect(arena.earlyMetaBadge).toHaveCount(0);
    await expect(arena.statsWindow).toContainText("Herald–Ancient / patch / 0.1M matches");

    expect(requestedUrls).toContainEqual(
      expect.stringContaining(`/data/meta-snapshot.json?v=${settledHash}`),
    );
    expect(requestedUrls).toContainEqual(
      expect.stringContaining(`/data/matchups-snapshot.json?v=${settledHash}`),
    );
  });

  test("published Cloudflare Pages bundle includes _redirects, _headers, and stays within asset limits", () => {
    const redirectsPath = join(PUBLISH_WWWROOT, "_redirects");
    const headersPath = join(PUBLISH_WWWROOT, "_headers");

    expect(existsSync(redirectsPath)).toBe(true);
    expect(existsSync(headersPath)).toBe(true);

    const redirects = readFileSync(redirectsPath, "utf8");
    expect(redirects).toContain("/* /index.html 200");

    const headers = readFileSync(headersPath, "utf8");
    expect(headers).toMatch(/\/index\.html[\s\S]*Cache-Control:\s*no-cache/);
    expect(headers).toMatch(/\/data\/manifest\.json[\s\S]*Cache-Control:\s*no-cache/);

    const files = collectFiles(PUBLISH_WWWROOT);
    expect(files.length).toBeGreaterThan(0);
    expect(files.length).toBeLessThanOrEqual(CLOUDFLARE_MAX_FILE_COUNT);

    for (const file of files) {
      expect(file.size, `${file.path} exceeds 25 MiB Cloudflare Pages limit`).toBeLessThan(
        CLOUDFLARE_MAX_FILE_BYTES,
      );
    }
  });
});
