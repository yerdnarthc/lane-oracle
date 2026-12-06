import { expect, test } from "@playwright/test";
import { DraftArenaPage } from "../../pages/DraftArenaPage";

test.describe("Draft-Mirror Arena", () => {
  let arena: DraftArenaPage;

  test.beforeEach(async ({ page }) => {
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

    // Read-only context: the spotlight must not expose draft actions in this tracer bullet.
    await expect(arena.topPick.getByRole("button")).toHaveCount(0);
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
});
