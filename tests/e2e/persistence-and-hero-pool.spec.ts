import { expect, test } from "@playwright/test";
import { DraftArenaPage } from "../../pages/DraftArenaPage";

const PREFS_KEY = "laneoracle.prefs.v1";

test.describe("Persistence & Personal Hero Pool", () => {
  let arena: DraftArenaPage;

  test.beforeEach(async ({ page }) => {
    arena = new DraftArenaPage(page);
    await arena.goto();
  });

  test("excludes a hero across reloads and restores it when un-excluded", async ({ page }) => {
    const initialTopHero = (await arena.topPickName.textContent())!.trim();

    // Star first, then exclude: Personal Exclusions must subtract from the Comfort badge count
    await arena.topPickComfortButton.click();
    await expect(arena.comfortModeToggle).toHaveText("★ Comfort (1)");

    await arena.topPickExcludeButton.click();

    await expect(arena.topPickName).not.toHaveText(initialTopHero);
    await expect(arena.excludedHeroesBar).toBeVisible();
    await expect(arena.excludedHeroesBar).toContainText(initialTopHero);
    await expect(arena.comfortModeToggle).toHaveText("★ Comfort");

    const saved = await page.evaluate((key) => window.localStorage.getItem(key), PREFS_KEY);
    expect(saved).toBeTruthy();
    const parsed = JSON.parse(saved!);
    expect(parsed.version).toBe(1);
    expect(parsed.excludedHeroIds.length).toBe(1);

    await page.reload();
    await expect(arena.draftArena).toBeVisible({ timeout: 15_000 });

    await expect(arena.topPickName).not.toHaveText(initialTopHero);
    await expect(arena.excludedHeroesBar).toBeVisible();
    await expect(arena.excludedHeroesBar).toContainText(initialTopHero);
    await expect(arena.comfortModeToggle).toHaveText("★ Comfort");

    await arena.excludedHeroesBar
      .getByRole("button", { name: `Restore ${initialTopHero} from Personal Exclusions` })
      .click();

    await expect(arena.excludedHeroesBar).toHaveCount(0);
    await expect(arena.topPickName).toHaveText(initialTopHero);
    await expect(arena.comfortModeToggle).toHaveText("★ Comfort (1)");

    await page.reload();
    await expect(arena.draftArena).toBeVisible({ timeout: 15_000 });
    await expect(arena.excludedHeroesBar).toHaveCount(0);
    await expect(arena.topPickName).toHaveText(initialTopHero);
    await expect(arena.comfortModeToggle).toHaveText("★ Comfort (1)");
  });

  test("stars Comfort Pool heroes, intersects with active filters, and persists across reloads", async ({
    page,
  }) => {
    await arena.positionTab(1).click();
    await expect(arena.positionTab(1)).toHaveAttribute("aria-pressed", "true");
    const pos1TopHero = (await arena.topPickName.textContent())!.trim();

    await arena.topPickComfortButton.click();
    await expect(arena.topPickComfortButton).toHaveAttribute("aria-pressed", "true");
    await expect(arena.comfortModeToggle).toHaveText("★ Comfort (1)");

    await arena.comfortModeToggle.click();
    await expect(arena.comfortModeToggle).toHaveAttribute("aria-pressed", "true");
    await expect(arena.topPickName).toHaveText(pos1TopHero);
    await expect(arena.topPickPosition).toContainText("Pos 1");
    // Only 1 comfort hero starred -> <3 near-match fallback relaxes Comfort Pool first
    await expect(arena.nearMatchBanner).toBeVisible();
    await expect(arena.nearMatchBanner).toContainText("Comfort Pool");

    await page.reload();
    await expect(arena.draftArena).toBeVisible({ timeout: 15_000 });

    await expect(arena.comfortModeToggle).toHaveAttribute("aria-pressed", "true");
    await expect(arena.comfortModeToggle).toHaveText("★ Comfort (1)");
    await expect(arena.positionTab(1)).toHaveAttribute("aria-pressed", "true");
    await expect(arena.topPickName).toHaveText(pos1TopHero);
    await expect(arena.topPickPosition).toContainText("Pos 1");

    // Switching to Pos 5 must intersect with active Position filter (Pos 1 comfort hero drops out)
    await arena.positionTab(5).click();
    await expect(arena.positionTab(5)).toHaveAttribute("aria-pressed", "true");
    await expect(arena.topPickName).not.toHaveText(pos1TopHero);
    await expect(arena.topPickPosition).toContainText("Pos 5");
  });

  test("resets ephemeral Draft Board on reload while preserving persisted criteria and Personal Hero Pool", async ({
    page,
  }) => {
    await arena.positionTab(3).click();
    await arena.topPickComfortButton.click();

    await arena.pickIntoAllySlot(1, "Vengeful");
    await arena.pickIntoEnemySlot(1, "Spectre");
    await arena.banHero("Zeus");
    await arena.quickPickInput.fill("Axe");

    await expect(arena.allySlot(1)).toContainText("Vengeful Spirit");
    await expect(arena.enemySlot(1)).toContainText("Spectre");
    await expect(arena.bannedStrip).toContainText("Zeus");

    await page.reload();
    await expect(arena.draftArena).toBeVisible({ timeout: 15_000 });

    // Ephemeral Draft Board resets cleanly
    await expect(arena.allySlot(1)).toContainText("Empty");
    await expect(arena.enemySlot(1)).toContainText("Empty");
    await expect(arena.bannedStrip).toContainText("No bans on the board");
    await expect(arena.quickPickInput).toHaveValue("");
    await expect(arena.shortlistSubtitle).toContainText("Empty Draft Board");

    // Persisted criteria & Personal Hero Pool survive reload
    await expect(arena.positionTab(3)).toHaveAttribute("aria-pressed", "true");
    await expect(arena.comfortModeToggle).toContainText("Comfort (1)");
  });

  test("recovers cleanly from corrupt localStorage payloads and prunes unknown hero IDs", async ({
    page,
  }) => {
    const corruptPayloads = [
      "{not valid json",
      JSON.stringify({
        version: 99,
        position: 1,
        primaryAttribute: 0,
        traits: [],
        maxComplexity: 3,
        noMicroOnly: false,
        comfortPoolOnly: true,
        excludedHeroIds: [],
        comfortHeroIds: [],
      }),
      JSON.stringify({
        version: 1,
        position: "Pos1",
        primaryAttribute: 0,
        traits: [],
        maxComplexity: 3,
        noMicroOnly: false,
        comfortPoolOnly: false,
        excludedHeroIds: ["not-an-id"],
        comfortHeroIds: [],
      }),
    ];

    for (const payload of corruptPayloads) {
      await page.evaluate(({ key, value }) => window.localStorage.setItem(key, value), {
        key: PREFS_KEY,
        value: payload,
      });
      await page.reload();
      await expect(arena.draftArena).toBeVisible({ timeout: 15_000 });
      await expect(arena.positionTab("any")).toHaveAttribute("aria-pressed", "true");
      await expect(arena.comfortModeToggle).toHaveAttribute("aria-pressed", "false");
      await expect(arena.excludedHeroesBar).toHaveCount(0);
      await expect(arena.errorBanner).toBeHidden();
    }

    // Valid payload with unknown hero_ids -> unknown IDs silently pruned, valid filter preserved
    const withUnknownHeroIds = JSON.stringify({
      version: 1,
      position: 5,
      primaryAttribute: 0,
      traits: [],
      maxComplexity: 3,
      noMicroOnly: false,
      comfortPoolOnly: false,
      excludedHeroIds: [999999],
      comfortHeroIds: [888888],
    });

    await page.evaluate(({ key, value }) => window.localStorage.setItem(key, value), {
      key: PREFS_KEY,
      value: withUnknownHeroIds,
    });
    await page.reload();
    await expect(arena.draftArena).toBeVisible({ timeout: 15_000 });
    await expect(arena.positionTab(5)).toHaveAttribute("aria-pressed", "true");
    await expect(arena.excludedHeroesBar).toHaveCount(0);
    await expect(arena.comfortModeToggle).toHaveText("★ Comfort");
  });
});
