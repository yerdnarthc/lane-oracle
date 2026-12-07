import { expect, type Locator, type Page } from "@playwright/test";

/**
 * Shared page object for the published Draft-Mirror Arena. All locators are
 * semantic roles or stable data-testid attributes; no CSS classes or waits.
 */
export class DraftArenaPage {
  constructor(private readonly page: Page) {}

  async goto(path = "/"): Promise<void> {
    await this.page.goto(path);
    await expect(this.draftArena).toBeVisible({ timeout: 15_000 });
  }

  get draftArena(): Locator {
    return this.page.getByTestId("draft-arena");
  }

  get heading(): Locator {
    return this.page.getByRole("heading", { level: 1, name: "LaneOracle" });
  }

  get patchBadge(): Locator {
    return this.page.getByTestId("arena-patch");
  }

  get earlyMetaBadge(): Locator {
    return this.page.getByTestId("early-meta-badge");
  }

  get statsWindow(): Locator {
    return this.page.getByTestId("stats-window");
  }

  get alliedTeam(): Locator {
    return this.page.getByTestId("allied-team");
  }

  get enemyTeam(): Locator {
    return this.page.getByTestId("enemy-team");
  }

  get youSlot(): Locator {
    return this.page.getByTestId("you-slot");
  }

  allySlot(slot: number): Locator {
    return this.page.getByTestId(`ally-slot-${slot}`);
  }

  enemySlot(slot: number): Locator {
    return this.page.getByTestId(`enemy-slot-${slot}`);
  }

  get quickPickInput(): Locator {
    return this.page.getByTestId("quick-pick-input");
  }

  get bannedStrip(): Locator {
    return this.page.getByTestId("banned-strip");
  }

  get banTarget(): Locator {
    return this.page.getByTestId("ban-target");
  }

  get resetBoard(): Locator {
    return this.page.getByTestId("reset-board");
  }

  get captureTargetLabel(): Locator {
    return this.page.getByTestId("capture-target-label");
  }

  get quickPickResults(): Locator {
    return this.page.getByTestId("quick-pick-results");
  }

  quickPickOption(slug: string): Locator {
    return this.page.getByTestId(`quick-pick-option-${slug}`);
  }

  bannedHero(slug: string): Locator {
    return this.page.getByTestId(`banned-hero-${slug}`);
  }

  get shortlist(): Locator {
    return this.page.getByTestId("meta-shortlist");
  }

  get shortlistSubtitle(): Locator {
    return this.page.getByTestId("shortlist-subtitle");
  }

  async pickIntoAllySlot(slot: number, query: string): Promise<void> {
    await this.allySlot(slot).click();
    await this.quickPickInput.fill(query);
    await this.quickPickInput.press("Enter");
  }

  async pickIntoEnemySlot(slot: number, query: string): Promise<void> {
    await this.enemySlot(slot).click();
    await this.quickPickInput.fill(query);
    await this.quickPickInput.press("Enter");
  }

  async banHero(query: string): Promise<void> {
    await this.banTarget.click();
    await this.quickPickInput.fill(query);
    await this.quickPickInput.press("Enter");
  }

  get recommendationCount(): Locator {
    return this.page.getByTestId("recommendation-count");
  }

  get topPick(): Locator {
    return this.page.getByTestId("top-pick");
  }

  get topPickRank(): Locator {
    return this.page.getByTestId("top-pick-rank");
  }

  get topPickName(): Locator {
    return this.page.getByTestId("top-pick-name");
  }

  get topPickPosition(): Locator {
    return this.page.getByTestId("top-pick-position");
  }

  get topPickNote(): Locator {
    return this.page.getByTestId("top-pick-note");
  }

  get topPickEdge(): Locator {
    return this.page.getByTestId("top-pick-edge");
  }

  get topPickInnate(): Locator {
    return this.page.getByTestId("top-pick-innate");
  }

  get topPickInnateIcon(): Locator {
    return this.page.getByTestId("top-pick-innate-icon");
  }

  get topPickInnateName(): Locator {
    return this.page.getByTestId("top-pick-innate-name");
  }

  runnerUp(rank: number): Locator {
    return this.page.getByTestId(`runner-up-${rank}`);
  }

  recommendationRow(rank: number): Locator {
    return this.page.getByTestId(`recommendation-row-${rank}`);
  }

  get filterRibbon(): Locator {
    return this.page.getByTestId("filter-ribbon");
  }

  positionTab(position: "any" | 1 | 2 | 3 | 4 | 5): Locator {
    return this.page.getByTestId(`filter-pos-${position}`);
  }

  attributeButton(attribute: "strength" | "agility" | "intelligence" | "universal"): Locator {
    return this.page.getByTestId(`filter-attr-${attribute}`);
  }

  get toggleCriteriaDrawer(): Locator {
    return this.page.getByTestId("toggle-criteria-drawer");
  }

  get criteriaDrawer(): Locator {
    return this.page.getByTestId("criteria-drawer");
  }

  traitButton(
    trait:
      "initiator" | "frontline" | "hardcc" | "burst" | "waveclear" | "save" | "pusher" | "escape",
  ): Locator {
    return this.page.getByTestId(`filter-trait-${trait}`);
  }

  complexityButton(level: 1 | 2 | 3): Locator {
    return this.page.getByTestId(`filter-complexity-${level}`);
  }

  get noMicroCheckbox(): Locator {
    return this.page.getByTestId("filter-no-micro");
  }

  get clearFilters(): Locator {
    return this.page.getByTestId("clear-filters");
  }

  get positionOverlapWarning(): Locator {
    return this.page.getByTestId("position-overlap-warning");
  }

  get nearMatchBanner(): Locator {
    return this.page.getByTestId("near-match-banner");
  }

  get comfortModeToggle(): Locator {
    return this.page.getByTestId("filter-comfort-only");
  }

  get excludedHeroesBar(): Locator {
    return this.page.getByTestId("excluded-heroes-bar");
  }

  get clearExclusionsButton(): Locator {
    return this.page.getByTestId("clear-exclusions");
  }

  unexcludeHeroButton(slug: string): Locator {
    return this.page.getByTestId(`unexclude-hero-${slug}`);
  }

  comfortToggle(slug: string): Locator {
    return this.page.getByTestId(`comfort-toggle-${slug}`);
  }

  excludeHeroButton(slug: string): Locator {
    return this.page.getByTestId(`exclude-hero-${slug}`);
  }

  get topPickComfortButton(): Locator {
    return this.topPick.getByRole("button", { name: /Comfort Pool/ });
  }

  get topPickExcludeButton(): Locator {
    return this.topPick.getByRole("button", { name: /^Exclude / });
  }

  get errorBanner(): Locator {
    return this.page.getByRole("alert");
  }
}
