import { expect, test } from "@playwright/test";
import { DraftArenaPage } from "../../pages/DraftArenaPage";

test.describe("Gruvbox UI/UX polish, motion & responsive ergonomics", () => {
  test("desktop 1280x800 shows arena header, filter ribbon, and #1 Top Pick above the fold with zero overflow", async ({
    page,
  }) => {
    const consoleErrors: string[] = [];
    const pageErrors: string[] = [];
    page.on("console", (msg) => {
      if (msg.type() === "error") {
        consoleErrors.push(msg.text());
      }
    });
    page.on("pageerror", (error) => pageErrors.push(error.message));

    await page.setViewportSize({ width: 1280, height: 800 });
    const arena = new DraftArenaPage(page);
    await arena.goto();

    const overflow = await page.evaluate(() => ({
      scrollWidth: document.documentElement.scrollWidth,
      innerWidth: window.innerWidth,
    }));
    expect(overflow.scrollWidth).toBeLessThanOrEqual(overflow.innerWidth);

    const alliedBox = await arena.alliedTeam.boundingBox();
    const enemyBox = await arena.enemyTeam.boundingBox();
    const filterBox = await arena.filterRibbon.boundingBox();
    const topPickBox = await arena.topPick.boundingBox();

    expect(alliedBox).not.toBeNull();
    expect(enemyBox).not.toBeNull();
    expect(filterBox).not.toBeNull();
    expect(topPickBox).not.toBeNull();

    // Allied and enemy teams sit side-by-side on desktop.
    expect(Math.abs(alliedBox!.y - enemyBox!.y)).toBeLessThan(8);
    expect(alliedBox!.x + alliedBox!.width).toBeLessThan(enemyBox!.x);

    // Arena header, filter ribbon, and #1 Top Pick spotlight fit cleanly above the fold.
    expect(filterBox!.y + filterBox!.height).toBeLessThanOrEqual(800);
    expect(topPickBox!.y + topPickBox!.height).toBeLessThanOrEqual(800);
    expect(topPickBox!.x).toBeGreaterThanOrEqual(0);
    expect(topPickBox!.x + topPickBox!.width).toBeLessThanOrEqual(1280);

    expect(consoleErrors).toEqual([]);
    expect(pageErrors).toEqual([]);
  });

  test("half-screen 960x900 keeps 3-column Draft-Mirror Arena and #1 Top Pick above the fold with zero overflow", async ({
    page,
  }) => {
    await page.setViewportSize({ width: 960, height: 900 });
    const arena = new DraftArenaPage(page);
    await arena.goto();

    const overflow = await page.evaluate(() => ({
      scrollWidth: document.documentElement.scrollWidth,
      innerWidth: window.innerWidth,
    }));
    expect(overflow.scrollWidth).toBeLessThanOrEqual(overflow.innerWidth);

    const alliedBox = await arena.alliedTeam.boundingBox();
    const enemyBox = await arena.enemyTeam.boundingBox();
    const filterBox = await arena.filterRibbon.boundingBox();
    const topPickBox = await arena.topPick.boundingBox();

    expect(alliedBox).not.toBeNull();
    expect(enemyBox).not.toBeNull();
    expect(filterBox).not.toBeNull();
    expect(topPickBox).not.toBeNull();

    // Allied and enemy teams stay side-by-side at 960px half-screen width.
    expect(Math.abs(alliedBox!.y - enemyBox!.y)).toBeLessThan(8);
    expect(alliedBox!.x + alliedBox!.width).toBeLessThan(enemyBox!.x);

    // Arena header, filter ribbon, and #1 Top Pick fit cleanly above the fold.
    expect(filterBox!.y + filterBox!.height).toBeLessThanOrEqual(900);
    expect(topPickBox!.y + topPickBox!.height).toBeLessThanOrEqual(900);
    expect(topPickBox!.x + topPickBox!.width).toBeLessThanOrEqual(960);
  });

  test("mobile 375x812 renders cleanly without horizontal page overflow", async ({ page }) => {
    await page.setViewportSize({ width: 375, height: 812 });
    const arena = new DraftArenaPage(page);
    await arena.goto();

    const overflow = await page.evaluate(() => ({
      scrollWidth: document.documentElement.scrollWidth,
      innerWidth: window.innerWidth,
    }));
    expect(overflow.scrollWidth).toBeLessThanOrEqual(overflow.innerWidth);

    await expect(arena.heading).toBeVisible();
    await expect(arena.quickPickInput).toBeVisible();
    await expect(arena.filterRibbon).toBeVisible();
    await expect(arena.topPick).toBeVisible();

    await arena.toggleCriteriaDrawer.click();
    await expect(arena.criteriaDrawer).toBeVisible();

    for (const target of [
      page.getByTestId("filter-trait-initiator"),
      page.getByTestId("filter-complexity-1"),
      page.locator('label:has([data-testid="filter-no-micro"])'),
    ]) {
      await expect(async () => {
        const box = await target.boundingBox();
        expect(box).not.toBeNull();
        expect(box!.height).toBeGreaterThanOrEqual(43.9);
      }).toPass();
    }
  });

  test("keyboard-first ergonomics: / focuses quick-pick, Escape clears search and closes criteria drawer, Arrow+Enter assigns hero", async ({
    page,
  }) => {
    const arena = new DraftArenaPage(page);
    await arena.goto();

    // Global `/` focuses the quick-pick input once OnAfterRenderAsync registers shortcuts.js.
    await expect(async () => {
      await page.keyboard.press("/");
      await expect(arena.quickPickInput).toBeFocused({ timeout: 500 });
    }).toPass();

    // Typing opens results; Escape clears the query and dismisses the dropdown.
    await arena.quickPickInput.fill("Spec");
    await expect(arena.quickPickResults).toBeVisible();
    await page.keyboard.press("Escape");
    await expect(arena.quickPickInput).toHaveValue("");
    await expect(arena.quickPickResults).toHaveCount(0);

    // ArrowDown + Enter assigns the highlighted match to Enemy 1.
    await arena.quickPickInput.fill("a");
    await expect(arena.quickPickResults).toBeVisible();
    await page.keyboard.press("ArrowDown");
    await page.keyboard.press("Enter");
    await expect(arena.enemySlot(1)).not.toContainText("Empty");

    // Opening the secondary criteria drawer and pressing Escape closes it.
    await arena.toggleCriteriaDrawer.click();
    await expect(arena.criteriaDrawer).toBeVisible();
    await page.keyboard.press("Escape");
    await expect(arena.criteriaDrawer).toHaveCount(0);
  });

  test("preserves read-only Innate Ability spotlight ergonomics and respects prefers-reduced-motion", async ({
    page,
  }) => {
    await page.emulateMedia({ reducedMotion: "reduce" });
    await page.setViewportSize({ width: 960, height: 900 });
    const arena = new DraftArenaPage(page);
    await arena.goto();

    await expect(page.locator("main")).toHaveCount(1);
    await expect(page.locator("main")).toBeVisible();
    await expect(arena.topPick.locator('[tabindex="0"]')).toHaveCount(0);

    await expect(arena.topPickInnate).toBeVisible();
    await expect(arena.topPickInnateIcon).toBeVisible();
    await expect(arena.topPickInnateName).not.toBeEmpty();
    await expect(arena.topPickInnate.getByRole("button")).toHaveCount(0);
    await expect(arena.topPickInnate.getByRole("link")).toHaveCount(0);

    const innateBox = await arena.topPickInnate.boundingBox();
    expect(innateBox).not.toBeNull();
    expect(innateBox!.x + innateBox!.width).toBeLessThanOrEqual(960);

    const animationDuration = await arena.topPick.evaluate(
      (element) => getComputedStyle(element).animationDuration,
    );
    expect(Number.parseFloat(animationDuration)).toBeLessThanOrEqual(0.01);
  });
});
