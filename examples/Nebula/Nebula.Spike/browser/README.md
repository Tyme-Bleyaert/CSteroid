# Gallery browser checks

Run the functional and accessibility gallery from this project's parent directory.

```
npm ci --no-audit --no-fund
npx playwright install chromium firefox webkit
npm run verify:browser
```

Set `NEBULA_TFM=net8.0` to check .NET 8. The default is .NET 10. Set `NEBULA_BROWSER` or `NEBULA_FRAMEWORK` to narrow a local run.

## Visual regression

The .NET 10 Chromium run compares desktop, mobile, and open-modal screenshots for Plain, Bootstrap, Tailwind, and Bulma. Animations are disabled and the browser context requests reduced motion. Baselines are platform-specific under `baselines/<platform>/net10.0`.

```
npm run verify:browser -- --visual
```

A pixel mismatch fails the run and writes the actual image and a diff under `artifacts/nebula-m2-browser/net10.0`. Review that evidence before changing a baseline.

After an intentional visual change, update the current platform's baselines.

```
npm run verify:browser -- --visual --update-visual
```

Review every changed image. Do not use the update command to make an unexplained regression pass. The Windows CI job consumes the `win32` baselines. Other platforms need their own reviewed baseline directory before `--visual` can pass there.
