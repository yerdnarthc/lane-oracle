import { expect, test } from "@playwright/test";
import { DraftArenaPage } from "../../pages/DraftArenaPage";

test.describe("Draft-Mirror Arena", () => {
  let arena: DraftArenaPage;

  test.beforeEach(async ({ page }) => {
    await page.route("**/data/manifest.json", async (route) => {
      await route.fulfill({
        status: 200,
        contentType: "application/json",
        body: JSON.stringify({
          schemaVersion: 1,
          patch: "7.42a",
          patchTimestamp: 1764938051,
          statsWindow: "7 days",
          sampleSize: 25696284,
          generatedAt: "2026-12-05T12:34:11.141Z",
          snapshotHash: "90c4f9db9544",
          heroesFile: "meta-snapshot.json",
          matchupsFile: "matchups-snapshot.json",
          assetCount: 0,
          assets: {},
        }),
      });
    });

    arena = new DraftArenaPage(page);
    await arena.goto();
  });

  test("renders the 5v5 arena shell with four allied slots, YOU, and five enemy slots", async () => {
    await expect(arena.heading).toBeVisible();
    await expect(arena.draftArena).toBeVisible();
    await expect(arena.patchBadge).toContainText(/Patch 7\./);
    await expect(arena.statsWindow).toContainText("Herald–Ancient");
    await expect(arena.statsWindow).toContainText("7 days");

    await expect(arena.alliedTeam).toBeVisible();
    for (let slot = 1; slot <= 4; slot += 1) {
      await expect(arena.allySlot(slot)).toBeVisible();
      await expect(arena.allySlot(slot)).toContainText("Empty");
    }

    await expect(arena.youSlot).toBeVisible();
    await expect(arena.youSlot).toContainText("YOU");

    await expect(arena.enemyTeam).toBeVisible();
    for (let slot = 1; slot <= 5; slot += 1) {
      await expect(arena.enemySlot(slot)).toBeVisible();
      await expect(arena.enemySlot(slot)).toContainText("Empty");
    }

    await expect(arena.quickPickInput).toBeVisible();
    await expect(arena.quickPickInput).toBeEnabled();
    await expect(arena.bannedStrip).toBeVisible();
    await expect(arena.bannedStrip).toContainText("No bans on the board");
    await expect(arena.resetBoard).toBeDisabled();
  });

  test("renders the ranked meta shortlist hierarchy from #1 through #9", async () => {
    await expect(arena.shortlist).toBeVisible();
    await expect(arena.recommendationCount).toHaveText("9 recommendations");

    await expect(arena.topPick).toBeVisible();
    await expect(arena.topPickRank).toHaveText("#1 Top Pick");
    await expect(arena.topPickName).not.toBeEmpty();
    await expect(arena.topPickPosition).toContainText("Pos ");
    await expect(arena.topPickNote).toContainText("Patch meta fit");
    await expect(arena.topPickEdge).toContainText("% WR");

    await expect(arena.runnerUp(2)).toBeVisible();
    await expect(arena.runnerUp(3)).toBeVisible();

    for (let rank = 4; rank <= 9; rank += 1) {
      await expect(arena.recommendationRow(rank)).toBeVisible();
    }

    await expect(arena.recommendationRow(10)).toHaveCount(0);
  });

  test("shows the Innate Ability as read-only spotlight context", async () => {
    await expect(arena.topPickInnate).toBeVisible();
    await expect(arena.topPickInnateName).not.toBeEmpty();
    await expect(arena.topPickInnateIcon).toBeVisible();
    await expect(arena.topPickInnateIcon).toHaveAttribute("alt", "");

    const description = await arena.topPickInnate.getAttribute("title");
    expect(description).toBeTruthy();
    expect(description!.length).toBeGreaterThan(20);

    // Read-only Innate Ability context: must not expose interactive controls.
    await expect(arena.topPickInnate.getByRole("button")).toHaveCount(0);
    await expect(arena.topPickInnate.getByRole("link")).toHaveCount(0);
    await expect(arena.topPick.getByRole("link")).toHaveCount(0);
    await expect(arena.topPick.getByRole("textbox")).toHaveCount(0);
  });

  test("supports 1-4 live picks via 1-click capture targets and Enter quick-pick with live spotlight updates", async () => {
    const initialTopPick = await arena.topPickName.textContent();
    expect(initialTopPick).toBeTruthy();

    // Pick Enemy 1: Spectre via 1-click target + Enter
    await arena.pickIntoEnemySlot(1, "Spectre");
    await expect(arena.enemySlot(1)).toContainText("Spectre");
    await expect(arena.shortlistSubtitle).toContainText("Live Draft Board");
    await expect(arena.topPickNote).not.toContainText("Patch meta fit");

    // Pick Ally 1: Vengeful Spirit
    await arena.pickIntoAllySlot(1, "Vengeful");
    await expect(arena.allySlot(1)).toContainText("Vengeful Spirit");

    // Pick Enemy 2: Wraith King (was #1 on empty board, must be excluded from candidates)
    await arena.pickIntoEnemySlot(2, "Wraith King");
    await expect(arena.enemySlot(2)).toContainText("Wraith King");
    await expect(arena.topPickName).not.toHaveText("Wraith King");

    // Pick Ally 2: Crystal Maiden
    await arena.pickIntoAllySlot(2, "Crystal");
    await expect(arena.allySlot(2)).toContainText("Crystal Maiden");

    // Spotlight and #2-#9 shortlist should update live and exclude all 4 drafted heroes
    await expect(arena.topPickNote).toContainText(/Strong vs|Synergizes with|Fills missing/);
    await expect(arena.recommendationCount).toHaveText("9 recommendations");
    await expect(arena.runnerUp(2)).not.toContainText("Patch meta fit");
    await expect(arena.runnerUp(3)).toBeVisible();
    await expect(arena.recommendationRow(4)).toBeVisible();
    await expect(arena.recommendationRow(9)).toBeVisible();

    const draftedHeroes = new Set(["Spectre", "Vengeful Spirit", "Wraith King", "Crystal Maiden"]);
    const topName = (await arena.topPickName.textContent())!.trim();
    expect(draftedHeroes.has(topName)).toBe(false);

    for (const rank of [2, 3]) {
      const runnerUpName = (await arena.runnerUp(rank).getByRole("heading").textContent())!.trim();
      expect(draftedHeroes.has(runnerUpName)).toBe(false);
    }

    for (let rank = 4; rank <= 9; rank += 1) {
      const rowHeroName = (await arena
        .recommendationRow(rank)
        .getByRole("cell")
        .nth(1)
        .textContent())!.trim();
      expect(draftedHeroes.has(rowHeroName)).toBe(false);
    }
  });

  test("excludes Banned Heroes without distorting Patch meta fit notes and supports 1-click removal and reset", async () => {
    const firstHero = (await arena.topPickName.textContent())!.trim();

    await arena.banHero(firstHero);
    const banChip = arena.bannedStrip.getByRole("button", {
      name: `Remove ${firstHero} from Banned Heroes`,
    });
    await expect(banChip).toBeVisible();
    await expect(arena.topPickName).not.toHaveText(firstHero);
    await expect(arena.topPickNote).toContainText("Patch meta fit");
    await expect(arena.resetBoard).toBeEnabled();

    // 1-click ban removal restores the hero to #1
    await banChip.click();
    await expect(arena.bannedStrip).toContainText("No bans on the board");
    await expect(arena.topPickName).toHaveText(firstHero);

    // Add a pick, clear it in 1 click, then verify Reset board clears all entries
    await arena.pickIntoEnemySlot(1, "Spectre");
    await expect(arena.enemySlot(1)).toContainText("Spectre");
    await arena.enemySlot(1).click();
    await expect(arena.enemySlot(1)).toContainText("Empty");

    await arena.pickIntoAllySlot(1, "Axe");
    await arena.banHero("Zeus");
    await arena.resetBoard.click();

    await expect(arena.allySlot(1)).toContainText("Empty");
    await expect(arena.bannedStrip).toContainText("No bans on the board");
    await expect(arena.topPickNote).toContainText("Patch meta fit");
    await expect(arena.resetBoard).toBeDisabled();
  });

  test("filters Candidate Heroes by Position and restores full shortlist with Any", async () => {
    await expect(arena.filterRibbon).toBeVisible();
    await expect(arena.positionTab("any")).toHaveAttribute("aria-pressed", "true");
    await expect(arena.youSlot).toHaveAttribute("aria-label", "Your pick slot, empty");

    await arena.positionTab(1).click();
    await expect(arena.positionTab(1)).toHaveAttribute("aria-pressed", "true");
    await expect(arena.youSlot).toContainText("Pos 1");
    await expect(arena.youSlot).toHaveAttribute("aria-label", "Your pick slot, Pos 1 (Carry)");
    await expect(arena.recommendationCount).toHaveText("5 recommendations");
    await expect(arena.nearMatchBanner).toHaveCount(0);

    await arena.positionTab("any").click();
    await expect(arena.positionTab("any")).toHaveAttribute("aria-pressed", "true");
    await expect(arena.youSlot).toHaveAttribute("aria-label", "Your pick slot, empty");
    await expect(arena.recommendationCount).toHaveText("9 recommendations");
  });

  test("shows an inline Position overlap warning only for primary-Position Allied Picks while preserving the filter", async () => {
    await arena.positionTab(1).click();
    await expect(arena.positionOverlapWarning).toHaveCount(0);

    // Legion Commander is Primary Pos 3 (flex Pos 1): must NOT trigger overlap warning
    await arena.pickIntoAllySlot(1, "Legion Commander");
    await expect(arena.allySlot(1)).toContainText("Legion Commander");
    await expect(arena.positionOverlapWarning).toHaveCount(0);

    // Spectre is Primary Pos 1: MUST trigger inline overlap warning inside the filter ribbon
    await arena.pickIntoAllySlot(2, "Spectre");
    await expect(arena.allySlot(2)).toContainText("Spectre");
    await expect(arena.positionOverlapWarning).toBeVisible();
    await expect(arena.filterRibbon.getByTestId("position-overlap-warning")).toContainText(
      "Spectre",
    );
    await expect(arena.positionOverlapWarning).toContainText("Pos 1 (Carry)");
    await expect(arena.positionTab(1)).toHaveAttribute("aria-pressed", "true");
  });

  test("applies AND Playstyle Traits and Complexity / No Micro inside the collapsible drawer", async () => {
    await expect(arena.criteriaDrawer).toHaveCount(0);
    await arena.toggleCriteriaDrawer.click();
    await expect(arena.criteriaDrawer).toBeVisible();

    await arena.traitButton("initiator").click();
    await arena.traitButton("hardcc").click();
    await arena.traitButton("frontline").click();

    await expect(arena.recommendationCount).toHaveText("3 recommendations");
    await expect(arena.nearMatchBanner).toHaveCount(0);

    // Reset filters, then verify Intelligence + Complexity <= 2 + No Micro excludes Invoker
    await arena.clearFilters.click();
    await arena.attributeButton("intelligence").click();
    await arena.complexityButton(2).click();
    await arena.noMicroCheckbox.check();

    await expect(arena.nearMatchBanner).toHaveCount(0);
    await expect(arena.shortlist).not.toContainText("Invoker");
  });

  test("triggers <3 near-match fallback with strict match pinned at #1 and relaxed filter labels", async () => {
    await arena.positionTab(5).click();
    await arena.toggleCriteriaDrawer.click();
    await arena.traitButton("hardcc").click();
    await arena.traitButton("save").click();

    // Only Vengeful Spirit strictly matches Pos 5 + Hard CC + Save
    await expect(arena.nearMatchBanner).toBeVisible();
    await expect(arena.nearMatchBanner).toContainText("Fewer than 3 strict Candidate Heroes (1)");
    await expect(arena.nearMatchBanner).toContainText("Playstyle Traits (partial)");
    await expect(arena.recommendationCount).toHaveText("5 recommendations");

    await expect(arena.topPickName).toHaveText("Vengeful Spirit");
    await expect(arena.topPickNote).not.toContainText("[Near-match:");

    await expect(arena.runnerUp(2)).toContainText(
      "[Near-match: relaxed Playstyle Traits (partial)]",
    );
    await expect(arena.runnerUp(3)).toContainText(
      "[Near-match: relaxed Playstyle Traits (partial)]",
    );
    await expect(arena.recommendationRow(4)).toContainText(
      "[Near-match: relaxed Playstyle Traits (partial)]",
    );
    await expect(arena.recommendationRow(5)).toContainText(
      "[Near-match: relaxed Playstyle Traits (partial)]",
    );
    await expect(arena.recommendationRow(6)).toHaveCount(0);
  });
});
