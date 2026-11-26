
## Testing rules

- Framework: Playwright with TypeScript
- Locator strategy: prefer getByRole, getByTestId. Never use CSS class selectors.
- Folder structure: tests/ for spec files, pages/ for page objects
- Naming: kebab-case for files. login-page.spec.ts, not LoginPage.test.ts
- Assertions: always use soft assertions where multiple checks exist
- Avoid all hard waits (page.waitForTimeout). Use auto-waiting or explicit waitFor conditions.
- Run command: npx playwright test
- CI: GitHub Actions with sharded parallel execution
