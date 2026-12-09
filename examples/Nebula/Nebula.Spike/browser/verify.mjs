import assert from "node:assert/strict";
import { spawn } from "node:child_process";
import { once } from "node:events";
import os from "node:os";
import { copyFile, mkdir, readFile, rm, writeFile } from "node:fs/promises";
import { fileURLToPath } from "node:url";
import AxeBuilder from "@axe-core/playwright";
import pixelmatch from "pixelmatch";
import { PNG } from "pngjs";
import { chromium, firefox, webkit } from "playwright";

const targetFramework = process.env.NEBULA_TFM ?? "net10.0";
const visualEnabled = process.argv.includes("--visual");
const updateVisualBaselines = process.argv.includes("--update-visual");
if (updateVisualBaselines && !visualEnabled) {
    throw new Error("--update-visual requires --visual.");
}
if (visualEnabled && targetFramework !== "net10.0") {
    throw new Error("Visual baselines are defined for net10.0 only.");
}
if (visualEnabled && process.env.NEBULA_BROWSER && process.env.NEBULA_BROWSER !== "chromium") {
    throw new Error("Visual baselines require Chromium.");
}
const visualBaselineDirectory = fileURLToPath(new URL(`../baselines/${process.platform}/${targetFramework}/`, import.meta.url));
const artifactDirectory = fileURLToPath(new URL(`../../../../artifacts/nebula-m2-browser/${targetFramework}/`, import.meta.url));
const frameworks = [
    { name: "Plain", version: "0", asset: "nebula.plain", port: 5171, background: "rgb(37, 99, 235)", foreground: "rgb(255, 255, 255)", display: "inline-flex" },
    { name: "Bootstrap", version: "5", asset: "nebula.bootstrap5", port: 5172, background: "rgb(13, 110, 253)", foreground: "rgb(255, 255, 255)", display: "inline-block" },
    { name: "Tailwind", version: "4", asset: "nebula.tailwind4", port: 5173, background: null, foreground: "rgb(255, 255, 255)", display: "inline-flex", stylesheet: "obj/NebulaBrowser/nebula.tailwind4.css", stylesheetSource: "../../../../src/CSteroid/CSteroid.Nebula/wwwroot/css/nebula.tailwind4.css" },
    { name: "Bulma", version: "1", asset: "nebula.bulma1", port: 5174, background: null, foreground: "rgb(0, 31, 26)", display: "inline-flex" }
].filter(framework => !process.env.NEBULA_FRAMEWORK || framework.name === process.env.NEBULA_FRAMEWORK);
const adapterAssets = ["nebula.plain", "nebula.bootstrap5", "nebula.tailwind4", "nebula.bulma1"];
const engines = Object.fromEntries(Object.entries({ chromium, firefox, webkit })
    .filter(([name]) => !process.env.NEBULA_BROWSER || name === process.env.NEBULA_BROWSER));
const servers = [];

function delay(milliseconds) {
    return new Promise(resolve => setTimeout(resolve, milliseconds));
}

function waitFor(page, predicate, argument) {
    return page.waitForFunction(predicate, argument, { timeout: 15000 });
}


function publishDirectory(framework) {
    return fileURLToPath(new URL(`../bin/Release/${targetFramework}/${framework.name}/publish/`, import.meta.url));
}

async function publishFramework(framework) {
    const applicationDirectory = publishDirectory(framework);
    const generatedDirectory = `${artifactDirectory}/generated/${framework.name}`;
    const projectDirectory = fileURLToPath(new URL("../", import.meta.url));
    if (framework.stylesheet) {
        await mkdir(`${projectDirectory}obj/NebulaBrowser`, { recursive: true });
        await copyFile(
            fileURLToPath(new URL(framework.stylesheetSource, import.meta.url)),
            `${projectDirectory}${framework.stylesheet}`);
    }
    await rm(applicationDirectory, { recursive: true, force: true });
    await rm(generatedDirectory, { recursive: true, force: true });
    const executable = process.platform === "win32" ? "dotnet.exe" : "dotnet";
    const properties = [
        `-p:NebulaCssFramework=${framework.name}`,
        `-p:NebulaCssFrameworkVersion=${framework.version}`,
        ...(framework.stylesheet ? [`-p:NebulaCssStylesheet=${framework.stylesheet}`] : []),
        "-p:EmitCompilerGeneratedFiles=true",
        `-p:CompilerGeneratedFilesOutputPath=${generatedDirectory}`
    ];
    async function run(step, args) {
        const child = spawn(executable, args, { cwd: projectDirectory, stdio: ["ignore", "pipe", "pipe"] });
        let output = "";
        child.stdout.on("data", chunk => { output += chunk; });
        child.stderr.on("data", chunk => { output += chunk; });
        const exitCode = await new Promise((resolve, reject) => {
            child.on("error", reject);
            child.on("exit", resolve);
        });
        await writeFile(`${artifactDirectory}/${step}-${framework.name}.log`, output);
        assert.equal(exitCode, 0, `${framework.name} ${step} failed.\n${output}`);
    }

    await run("build", [
        "build",
        "Nebula.Spike.csproj",
        "-c",
        "Release",
        "-f",
        targetFramework,
        "--no-restore",
        "-t:Rebuild",
        ...properties
    ]);
    await run("publish", [
        "publish",
        "Nebula.Spike.csproj",
        "-c",
        "Release",
        "-f",
        targetFramework,
        "--no-build",
        "--no-restore",
        "--output",
        applicationDirectory,
        ...properties
    ]);

    const generatedPath = `${generatedDirectory}/CSteroid.Nebula.Generator/CSteroid.Nebula.Generator.NebulaGenerator/Nebula.g.cs`;
    const generatedSource = await readFile(generatedPath, "utf8");
    assert.ok(generatedSource.includes(`_content/CSteroid.Nebula/css/${framework.asset}.css`));
    for (const asset of adapterAssets.filter(item => item !== framework.asset)) {
        assert.ok(!generatedSource.includes(`/css/${asset}.css`), `${framework.name} generated an unselected adapter asset`);
    }
}

async function startServer(framework) {
    const url = `http://127.0.0.1:${framework.port}`;
    const applicationDirectory = publishDirectory(framework);
    const applicationDll = `${applicationDirectory}Nebula.Spike.dll`;
    const executable = process.platform === "win32" ? "dotnet.exe" : "dotnet";
    const child = spawn(executable, [applicationDll], {
        cwd: applicationDirectory,
        env: {
            ...process.env,
            ASPNETCORE_ENVIRONMENT: "Production",
            ASPNETCORE_URLS: url,
            DOTNET_CLI_TELEMETRY_OPTOUT: "1"
        },
        stdio: ["ignore", "pipe", "pipe"]
    });
    const server = { child, framework: framework.name, url, log: [] };
    child.stdout.on("data", chunk => server.log.push(chunk.toString()));
    child.stderr.on("data", chunk => server.log.push(chunk.toString()));
    servers.push(server);

    for (let attempt = 0; attempt < 100; attempt++) {
        if (child.exitCode !== null) {
            throw new Error(`${framework.name} exited before startup.\n${server.log.join("")}`);
        }
        try {
            const response = await fetch(url, { signal: AbortSignal.timeout(1000) });
            if (response.ok) {
                return server;
            }
        } catch {
        }
        await delay(100);
    }

    throw new Error(`${framework.name} did not become ready.\n${server.log.join("")}`);
}

async function stopServers() {
    for (const server of servers.reverse()) {
        if (server.child.exitCode === null) {
            server.child.kill();
            await Promise.race([once(server.child, "exit"), delay(3000)]);
        }
        await writeFile(
            `${artifactDirectory}/server-${server.framework}.log`,
            server.log.join(""));
    }
}

async function captureVisual(page, browserName, frameworkName, state) {
    if (!visualEnabled || browserName !== "chromium") {
        return null;
    }

    await page.evaluate(() => document.fonts.ready);
    await page.evaluate(() => new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve))));
    const screenshot = await page.screenshot({ animations: "disabled", fullPage: state !== "modal" });
    const filename = `${browserName}-${frameworkName}-${state}.png`;
    await writeFile(`${artifactDirectory}${filename}`, screenshot);
    const baselinePath = `${visualBaselineDirectory}${filename}`;
    if (updateVisualBaselines) {
        await mkdir(visualBaselineDirectory, { recursive: true });
        await writeFile(baselinePath, screenshot);
        return { state, updated: true };
    }

    let baseline;
    try {
        baseline = await readFile(baselinePath);
    }
    catch (error) {
        throw new Error(`Missing visual baseline ${baselinePath}. Review the gallery, then run npm run verify:browser -- --visual --update-visual.`, { cause: error });
    }
    const expected = PNG.sync.read(baseline);
    const actual = PNG.sync.read(screenshot);
    assert.equal(actual.width, expected.width, `${filename} width changed`);
    assert.equal(actual.height, expected.height, `${filename} height changed`);
    const diff = new PNG({ width: actual.width, height: actual.height });
    const mismatchedPixels = pixelmatch(
        expected.data,
        actual.data,
        diff.data,
        actual.width,
        actual.height,
        { threshold: 0.1, includeAA: false });
    if (mismatchedPixels !== 0) {
        await writeFile(`${artifactDirectory}${browserName}-${frameworkName}-${state}-diff.png`, PNG.sync.write(diff));
    }
    assert.equal(mismatchedPixels, 0, `${filename} has ${mismatchedPixels} changed pixels`);
    return { state, mismatchedPixels, totalPixels: actual.width * actual.height };
}

async function verifyFunctional(browserName, browser, framework) {
    const visualResults = [];
    const context = await browser.newContext({
        viewport: { width: 1280, height: 900 },
        reducedMotion: "reduce"
    });
    const page = await context.newPage();
    const errors = [];
    const ignoredFrameworkConsoleErrors = [];
    const failedResponses = [];
    const requests = [];
    const nebulaResponses = [];
    page.on("pageerror", error => errors.push(error.message));
    page.on("console", message => {
        if (message.type() === "error") {
            const location = message.location();
            const entry = `${message.text()} ${JSON.stringify(location)}`;
            if (targetFramework === "net8.0" &&
                message.text() === "Permissions policy violation: unload is not allowed in this document." &&
                location.url.endsWith("/_framework/blazor.web.js")) {
                ignoredFrameworkConsoleErrors.push(entry);
            } else {
                errors.push(entry);
            }
        }
    });
    page.on("request", request => requests.push(request.url()));
    page.on("response", response => {
        if (response.status() >= 400) {
            failedResponses.push(`${response.status()} ${response.url()}`);
        }
        if (response.url().includes("/_content/CSteroid.Nebula/")) {
            nebulaResponses.push({ status: response.status(), url: response.url() });
        }
    });

    try {
        await page.goto(framework.url, { waitUntil: "networkidle" });
        assert.equal(await page.title(), "Nebula components");
        assert.equal(await page.locator("main").getAttribute("data-nebula-framework"), framework.name);

        const initialAccessibility = browserName === "chromium"
            ? await new AxeBuilder({ page }).analyze()
            : null;
        if (initialAccessibility) {
            assert.deepEqual(initialAccessibility.violations.map(violation => ({
                id: violation.id,
                impact: violation.impact,
                nodes: violation.nodes.map(node => node.target)
            })), []);
        }

        const stylesheetHrefs = await page.locator("link[rel='stylesheet']").evaluateAll(
            links => links.map(link => link.href));
        const selectedNebulaHrefs = stylesheetHrefs.filter(href => href.includes("/_content/CSteroid.Nebula/"));
        assert.equal(selectedNebulaHrefs.length, 1);
        assert.ok(selectedNebulaHrefs[0].includes(framework.asset));
        const nebulaStylesheetResponses = nebulaResponses.filter(response => response.url.includes("/css/"));
        assert.equal(nebulaStylesheetResponses.length, 1);
        assert.equal(nebulaStylesheetResponses[0].status, 200);
        assert.equal(requests.filter(url => /\.js(?:$|\?)/.test(url) && /bootstrap|tailwind|bulma/i.test(url)).length, 0);

        const externalFrameworkAsset = framework.name === "Bootstrap" || framework.name === "Bulma"
            ? `${framework.name.toLowerCase()}.min`
            : null;
        if (externalFrameworkAsset) {
            const frameworkIndex = stylesheetHrefs.findIndex(href => href.includes(externalFrameworkAsset));
            const nebulaIndex = stylesheetHrefs.findIndex(href => href.includes(framework.asset));
            const applicationIndex = stylesheetHrefs.findIndex(href => /\/app(?:\.[^/]+)?\.css(?:$|\?)/.test(href));
            assert.ok(frameworkIndex >= 0);
            assert.ok(frameworkIndex < nebulaIndex);
            assert.ok(nebulaIndex < applicationIndex);
        }
        for (const asset of ["bootstrap.min", "bulma.min"].filter(asset => asset !== externalFrameworkAsset)) {
            assert.equal(stylesheetHrefs.filter(href => href.includes(asset)).length, 0);
        }

        visualResults.push(await captureVisual(page, browserName, framework.name, "desktop"));
        await page.setViewportSize({ width: 390, height: 844 });
        visualResults.push(await captureVisual(page, browserName, framework.name, "mobile"));
        await page.setViewportSize({ width: 1280, height: 900 });

        const alert = page.getByRole("alert");
        assert.equal((await alert.textContent())?.trim(), "Your changes have been saved.");
        const alertStyle = await alert.evaluate(element => {
            const style = getComputedStyle(element);
            return {
                backgroundColor: style.backgroundColor,
                borderRadius: style.borderRadius,
                borderTopStyle: style.borderTopStyle
            };
        });
        assert.equal(alertStyle.borderRadius, "13px");
        assert.equal(alertStyle.borderTopStyle, "dashed");
        assert.notEqual(alertStyle.backgroundColor, "rgba(0, 0, 0, 0)");
        assert.notEqual(alertStyle.backgroundColor, "transparent");

        const badge = page.locator(".gallery-badge");
        assert.equal(await badge.textContent(), "New");
        assert.notEqual(await badge.evaluate(element => getComputedStyle(element).backgroundColor), "rgba(0, 0, 0, 0)");
        assert.equal(await badge.evaluate(element => getComputedStyle(element).borderTopStyle), "dashed");

        const card = page.locator(".account-card");
        assert.equal(await card.locator("[data-nebula-part='header']").textContent(), "Customer profile");
        assert.ok((await card.locator("[data-nebula-part='content']").textContent())?.includes("ada@example.com"));
        assert.equal(await card.locator("[data-nebula-part='footer']").textContent(), "Customer since 1843");
        assert.equal(await card.evaluate(element => getComputedStyle(element).borderRadius), "17px");
        assert.equal(await card.evaluate(element => getComputedStyle(element).borderTopStyle), "dashed");

        const spinner = page.getByRole("status", { name: "Loading customers", exact: true });
        assert.equal(await spinner.evaluate(element => getComputedStyle(element).width), "48px");
        assert.equal(await spinner.evaluate(element => getComputedStyle(element).height), "48px");
        assert.equal(await spinner.evaluate(element => getComputedStyle(element).animationName), "none");

        const progress = page.getByRole("progressbar", { name: "Upload progress", exact: true });
        const indicator = progress.locator("[data-nebula-part='indicator']");
        assert.equal(await progress.getAttribute("aria-valuemin"), "0");
        assert.equal(await progress.getAttribute("aria-valuemax"), "100");
        assert.equal(await progress.getAttribute("aria-valuenow"), "64");
        assert.equal(await indicator.getAttribute("style"), "width: 64%");
        assert.notEqual(await indicator.evaluate(element => getComputedStyle(element).backgroundColor), "rgba(0, 0, 0, 0)");

        const indeterminate = page.getByRole("progressbar", { name: "Synchronization progress", exact: true });
        const indeterminateIndicator = indeterminate.locator("[data-nebula-part='indicator']");
        assert.equal(await indeterminate.getAttribute("aria-valuenow"), null);
        assert.equal(await indeterminateIndicator.getAttribute("style"), null);
        assert.equal(await indeterminate.getAttribute("data-nebula-state"), "busy");
        assert.equal(await indeterminateIndicator.evaluate(element => getComputedStyle(element).animationName), "none");

        const button = page.getByRole("button", { name: "Save changes", exact: true });
        const buttonStyle = await button.evaluate(element => {
            const style = getComputedStyle(element);
            return {
                backgroundColor: style.backgroundColor,
                borderRadius: style.borderRadius,
                borderTopStyle: style.borderTopStyle,
                color: style.color,
                display: style.display
            };
        });
        assert.equal(buttonStyle.display, framework.display);
        assert.equal(buttonStyle.color, framework.foreground);
        assert.equal(buttonStyle.borderRadius, "19px");
        assert.equal(buttonStyle.borderTopStyle, "dashed");
        if (framework.background) {
            assert.equal(buttonStyle.backgroundColor, framework.background);
        } else {
            assert.notEqual(buttonStyle.backgroundColor, "rgba(0, 0, 0, 0)");
            assert.notEqual(buttonStyle.backgroundColor, "transparent");
        }

        await button.click();
        await waitFor(page, () => document.querySelector("#click-count")?.textContent === "1");
        const disabledButton = page.getByRole("button", { name: "Delete disabled", exact: true });
        assert.equal(await disabledButton.isDisabled(), true);
        await disabledButton.dispatchEvent("click");
        assert.equal(await page.locator("#disabled-click-count").textContent(), "0");
        const busyButton = page.getByRole("button", { name: "Busy action", exact: true });
        assert.equal(await busyButton.isDisabled(), true);
        assert.equal(await busyButton.getAttribute("aria-busy"), "true");
        assert.equal(await busyButton.getAttribute("data-nebula-state"), "busy");
        await busyButton.dispatchEvent("click");
        assert.equal(await page.locator("#busy-click-count").textContent(), "0");

        const root = page.locator(".spike-disclosure");
        const trigger = page.locator(".spike-disclosure__trigger");
        const content = page.locator(".spike-disclosure__content");
        assert.equal(await trigger.getAttribute("aria-expanded"), "false");
        assert.equal(await trigger.getAttribute("aria-controls"), await content.getAttribute("id"));
        assert.equal(await content.getAttribute("aria-labelledby"), await trigger.getAttribute("id"));
        assert.equal(await content.getAttribute("role"), "region");
        assert.equal(await content.isHidden(), true);

        await trigger.focus();
        assert.equal(await trigger.evaluate(element => element === document.activeElement), true);
        await trigger.press("Enter");
        await waitFor(page, () => document.querySelector(".spike-disclosure__trigger")?.getAttribute("aria-expanded") === "true");
        assert.equal(await content.isVisible(), true);
        assert.equal(await page.locator("#panel-state").textContent(), "Panel is open");
        assert.equal(await trigger.evaluate(element => element === document.activeElement), true);

        await trigger.press("Space");
        await waitFor(page, () => document.querySelector(".spike-disclosure__content")?.hasAttribute("hidden"));
        assert.equal(await page.locator("#disclosure-state").textContent(), "False");
        await trigger.press("Enter");
        await waitFor(page, () => document.querySelector("#panel-state")?.textContent === "Panel is open");
        await page.locator("#close-panel").click();
        await waitFor(page, () => document.querySelector(".spike-disclosure__content")?.hasAttribute("hidden"));
        await waitFor(page, () => document.activeElement === document.querySelector(".spike-disclosure__trigger"));

        const disclosureStyle = await root.evaluate(element => ({
            borderRadius: getComputedStyle(element).borderRadius
        }));
        assert.equal(disclosureStyle.borderRadius, "23px");
        assert.equal(await content.evaluate(element => getComputedStyle(element).backgroundColor), "rgb(255, 250, 205)");
        assert.notEqual(await trigger.evaluate(element => getComputedStyle(element).letterSpacing), "normal");

        const input = page.getByLabel("Customer name", { exact: true });
        const inputStyle = await input.evaluate(element => {
            const style = getComputedStyle(element);
            return { borderRadius: style.borderRadius, borderTopStyle: style.borderTopStyle };
        });
        assert.equal(inputStyle.borderRadius, "11px");
        assert.equal(inputStyle.borderTopStyle, "dashed");
        assert.equal(await input.getAttribute("aria-describedby"), "customer-name-help");
        await input.fill("Ada");
        await waitFor(page, () => document.querySelector("#customer-name-value")?.textContent === "Ada");
        await input.fill("");
        await page.locator("#validate-customer").click();
        await waitFor(page, () => document.querySelector("[data-nebula-component='text-input'][data-nebula-part='input']")?.getAttribute("aria-invalid") === "true");
        assert.equal(await input.getAttribute("data-nebula-state"), "invalid");
        await input.fill("Grace");
        await waitFor(page, () => document.querySelector("[data-nebula-component='text-input'][data-nebula-part='input']")?.getAttribute("aria-invalid") === "false");

        const checkbox = page.getByLabel("Accept terms", { exact: true });
        assert.equal(await checkbox.isChecked(), false);
        assert.equal(await checkbox.evaluate(element => getComputedStyle(element).outlineOffset), "4px");
        await checkbox.check();
        await waitFor(page, () => document.querySelector("#terms-value")?.textContent === "True");

        const basicPlan = page.getByLabel("Basic plan", { exact: true });
        const proPlan = page.getByLabel("Pro plan", { exact: true });
        assert.equal(await basicPlan.isChecked(), true);
        assert.equal(await proPlan.isChecked(), false);
        await proPlan.check();
        await waitFor(page, () => document.querySelector("#plan-value")?.textContent === "pro");
        assert.equal(await basicPlan.isChecked(), false);

        const notifications = page.getByRole("switch", { name: "Notifications", exact: true });
        assert.equal(await notifications.isChecked(), true);
        assert.equal(await notifications.evaluate(element => getComputedStyle(element).transitionDuration), "0s");
        await notifications.uncheck();
        await waitFor(page, () => document.querySelector("#notifications-value")?.textContent === "False");

        const theme = page.getByLabel("Theme", { exact: true });
        assert.equal(await theme.inputValue(), "light");
        assert.equal(await theme.evaluate(element => getComputedStyle(element).borderRadius), "7px");
        assert.equal(await theme.evaluate(element => getComputedStyle(element).borderTopStyle), "dashed");
        await theme.selectOption("dark");
        await waitFor(page, () => document.querySelector("#theme-value")?.textContent === "dark");

        const notes = page.getByLabel("Customer notes", { exact: true });
        assert.equal(await notes.inputValue(), "Initial notes");
        assert.equal(await notes.getAttribute("aria-describedby"), "customer-notes-help");
        assert.equal(await notes.evaluate(element => getComputedStyle(element).borderRadius), "9px");
        assert.equal(await notes.evaluate(element => getComputedStyle(element).borderTopStyle), "dashed");
        await notes.fill("Preferred email");
        await waitFor(page, () => document.querySelector("#notes-value")?.textContent === "Preferred email");
        await page.locator("#reset-notes").click();
        await waitFor(page, () => document.querySelector("[data-nebula-component='text-area'] textarea")?.value === "Reset notes");
        assert.equal(await notes.inputValue(), "Reset notes");
        assert.equal(await page.locator("#notes-value").textContent(), "Reset notes");

        const tabList = page.getByRole("tablist", { name: "Customer sections", exact: true });
        const profileTab = page.getByRole("tab", { name: "Profile", exact: true });
        const securityTab = page.getByRole("tab", { name: "Security", exact: true });
        const billingTab = page.getByRole("tab", { name: "Billing", exact: true });
        assert.equal(await profileTab.getAttribute("aria-selected"), "true");
        assert.equal(await securityTab.isDisabled(), true);
        assert.equal(await page.locator(".gallery-tabs__panel:visible").textContent(), "Profile details and preferences.");
        assert.notEqual(await profileTab.evaluate(element => getComputedStyle(element).letterSpacing), "normal");
        assert.equal(await page.locator(".gallery-tabs__panel:visible").evaluate(element => getComputedStyle(element).backgroundColor), "rgb(255, 250, 205)");
        await tabList.evaluate(element => {
            window.__nebulaTabKeys = [];
            element.addEventListener("keydown", event => {
                window.__nebulaTabKeys.push({ key: event.key, prevented: event.defaultPrevented });
            });
        });

        await profileTab.focus();
        await profileTab.press("ArrowRight");
        await waitFor(page, () => document.querySelector("#selected-tab")?.textContent === "2");
        await waitFor(page, () => document.activeElement?.textContent === "Billing");
        assert.equal(await page.locator(".gallery-tabs__panel:visible").textContent(), "Billing history and payment methods.");

        await billingTab.press("Home");
        await waitFor(page, () => document.querySelector("#selected-tab")?.textContent === "0");
        await profileTab.press("End");
        await waitFor(page, () => document.querySelector("#selected-tab")?.textContent === "2");
        await billingTab.press("ArrowLeft");
        await waitFor(page, () => document.querySelector("#selected-tab")?.textContent === "0");
        await page.keyboard.press("Tab");
        await waitFor(page, () => document.activeElement?.getAttribute("role") === "tabpanel");
        assert.deepEqual(await tabList.evaluate(() => window.__nebulaTabKeys), [
            { key: "ArrowRight", prevented: true },
            { key: "Home", prevented: true },
            { key: "End", prevented: true },
            { key: "ArrowLeft", prevented: true },
            { key: "Tab", prevented: false }
        ]);
        await securityTab.dispatchEvent("click");
        assert.equal(await page.locator("#selected-tab").textContent(), "0");
        await billingTab.click();
        await waitFor(page, () => document.querySelector("#selected-tab")?.textContent === "2");

        const tooltipRoot = page.locator(".gallery-tooltip");
        const tooltip = tooltipRoot.locator("[role='tooltip']");
        assert.equal(await tooltipRoot.getAttribute("aria-describedby"), await tooltip.getAttribute("id"));
        assert.equal(await tooltip.isHidden(), true);
        await tooltipRoot.focus();
        await waitFor(page, () => getComputedStyle(document.querySelector(".gallery-tooltip [role='tooltip']")).visibility === "visible");
        assert.equal(await tooltip.textContent(), "Customer data is retained for 30 days.");
        assert.equal(await tooltip.evaluate(element => getComputedStyle(element).zIndex), "1200");
        assert.equal(await tooltip.evaluate(element => getComputedStyle(element).transitionDuration), "0s");
        assert.equal(await tooltip.evaluate(element => getComputedStyle(element).borderTopStyle), "dashed");
        await tooltipRoot.evaluate(element => element.blur());
        await waitFor(page, () => getComputedStyle(document.querySelector(".gallery-tooltip [role='tooltip']")).visibility === "hidden");
        await tooltipRoot.hover();
        await waitFor(page, () => getComputedStyle(document.querySelector(".gallery-tooltip [role='tooltip']")).visibility === "visible");

        const modalRoot = page.locator(".customer-modal");
        const dialog = page.getByRole("dialog", { name: "Edit customer", exact: true });
        const openModal = page.getByRole("button", { name: "Open modal", exact: true });
        assert.equal(await modalRoot.isHidden(), true);
        await openModal.focus();
        await openModal.press("Enter");
        await waitFor(page, () => !document.querySelector(".customer-modal")?.hasAttribute("hidden"));
        await waitFor(page, () => document.activeElement?.id === "modal-done");
        await waitFor(page, () => document.body.style.overflow === "hidden");
        assert.equal(await dialog.evaluate(element => getComputedStyle(element).borderRadius), "17px");

        const openModalAccessibility = browserName === "chromium"
            ? await new AxeBuilder({ page }).analyze()
            : null;
        if (openModalAccessibility) {
            assert.deepEqual(openModalAccessibility.violations.map(violation => ({
                id: violation.id,
                impact: violation.impact,
                nodes: violation.nodes.map(node => node.target)
            })), []);
        }

        visualResults.push(await captureVisual(page, browserName, framework.name, "modal"));
        await page.keyboard.press("Shift+Tab");
        await waitFor(page, () => document.activeElement?.id === "modal-secondary");
        await page.keyboard.press("Tab");
        await waitFor(page, () => document.activeElement?.id === "modal-done");
        await openModal.evaluate(element => element.focus());
        await waitFor(page, () => document.activeElement === document.querySelector("[role='dialog']"));
        await page.keyboard.press("Escape");
        await waitFor(page, () => document.querySelector(".customer-modal")?.hasAttribute("hidden"));
        assert.equal(await page.locator("#modal-state").textContent(), "False");
        await waitFor(page, () => document.activeElement === document.querySelector(".open-modal"));
        await waitFor(page, () => document.body.style.overflow === "");

        await openModal.click();
        await waitFor(page, () => !document.querySelector(".customer-modal")?.hasAttribute("hidden"));
        await page.locator(".customer-modal__backdrop").click({ position: { x: 5, y: 5 } });
        await waitFor(page, () => document.querySelector(".customer-modal")?.hasAttribute("hidden"));

        await openModal.click();
        await waitFor(page, () => !document.querySelector(".customer-modal")?.hasAttribute("hidden"));
        await page.locator("#modal-done").click();
        await waitFor(page, () => document.querySelector(".customer-modal")?.hasAttribute("hidden"));

        await page.screenshot({
            path: `${artifactDirectory}/${browserName}-${framework.name}.png`,
            fullPage: true
        });
        assert.deepEqual(failedResponses, []);
        assert.deepEqual(errors, []);
        return {
            status: "passed",
            visual: visualResults.filter(result => result !== null),
            accessibility: {
                initialViolations: initialAccessibility?.violations.length,
                openModalViolations: openModalAccessibility?.violations.length
            },
            buttonStyle,
            inputStyle,
            ignoredFrameworkConsoleErrors,
            stylesheetHrefs,
            nebulaResponses
        };
    } finally {
        await context.close();
    }
}

await mkdir(artifactDirectory, { recursive: true });
try {
    for (const framework of frameworks) {
        await publishFramework(framework);
    }
    for (const framework of frameworks) {
        const server = await startServer(framework);
        framework.url = server.url;
    }

    const report = {
        timestamp: new Date().toISOString(),
        environment: {
            architecture: process.arch,
            loadAverage: os.loadavg(),
            logicalCoreCount: os.cpus().length,
            node: process.version,
            platform: process.platform,
            targetFramework,
            totalMemoryBytes: os.totalmem()
        },
        functional: {}
    };

    for (const [browserName, engine] of Object.entries(engines)) {
        const browser = await engine.launch({ headless: true });
        try {
            report.functional[browserName] = { version: browser.version() };
            for (const framework of frameworks) {
                console.log(`Verifying ${browserName}/${framework.name}`);
                report.functional[browserName][framework.name] = await verifyFunctional(
                    browserName,
                    browser,
                    framework);
            }
        } finally {
            await browser.close();
        }
    }

    const isCompleteReport = !process.env.NEBULA_FRAMEWORK && !process.env.NEBULA_BROWSER;
    const reportName = isCompleteReport
        ? "results.json"
        : `results-${frameworks.map(item => item.name).join("-")}-${Object.keys(engines).join("-")}-functional.json`;
    await writeFile(
        `${artifactDirectory}/${reportName}`,
        JSON.stringify(report, null, 2));
    console.log(JSON.stringify({
        functional: `${Object.keys(engines).length * frameworks.length} browser/framework combinations passed`,
        results: `${artifactDirectory}/${reportName}`
    }, null, 2));
} finally {
    await stopServers();
}
