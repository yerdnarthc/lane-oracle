import { expect, test } from "@playwright/test";
import { DraftArenaPage } from "../../pages/DraftArenaPage";

test.describe("Empty-board Draft-Mirror Arena", () => {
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
    await expect(arena.quickPickInput).toBeDisabled();
    await expect(arena.bannedStrip).toBeVisible();
    await expect(arena.bannedStrip).toContainText("No bans on the board");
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
});
