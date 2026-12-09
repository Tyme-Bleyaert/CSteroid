import assert from "node:assert/strict";
import { spawn } from "node:child_process";
import { once } from "node:events";
import { createRequire } from "node:module";
import { mkdir, rm, writeFile } from "node:fs/promises";
import { fileURLToPath } from "node:url";

const require = createRequire(new URL("../../Nebula.Spike/package.json", import.meta.url));
const { chromium } = require("playwright");
const projectDirectory = fileURLToPath(new URL("../", import.meta.url));
const artifactDirectory = fileURLToPath(new URL("../../../../artifacts/nebula-gallery-browser/", import.meta.url));
const publishDirectory = `${artifactDirectory}publish/`;
const url = "http://127.0.0.1:5785";
const executable = process.platform === "win32" ? "dotnet.exe" : "dotnet";
const components = [
    ["alert", "Alert"],
    ["badge", "Badge"],
    ["button", "Button"],
    ["card", "Card"],
    ["checkbox", "Checkbox"],
    ["disclosure", "Disclosure"],
    ["modal", "Modal"],
    ["navigation-link", "Navigation link"],
    ["progress", "Progress"],
    ["radio", "Radio"],
    ["select", "Select"],
    ["spinner", "Spinner"],
    ["switch", "Switch"],
    ["tabs", "Tabs"],
    ["text-area", "Text area"],
    ["text-input", "Text input"],
    ["tooltip", "Tooltip"]
];
const frameworks = [
    { id: "plain", asset: "nebula.plain", frameworkAsset: null, buttonClasses: ["nebula-button", "nebula-button--primary"] },
    { id: "bootstrap", asset: "nebula.bootstrap5", frameworkAsset: "bootstrap.min", buttonClasses: ["btn", "btn-primary"] },
    { id: "tailwind", asset: "nebula.tailwind4", frameworkAsset: null, buttonClasses: ["bg-blue-600", "inline-flex"] },
    { id: "bulma", asset: "nebula.bulma1", frameworkAsset: "bulma.min", buttonClasses: ["button", "is-primary"] }
];
const serverLog = [];
let server;
let browser;

function delay(milliseconds) {
    return new Promise(resolve => setTimeout(resolve, milliseconds));
}

async function runPublish() {
    const child = spawn(executable, [
        "publish",
        "Nebula.Gallery.csproj",
        "-c",
        "Release",
        "--no-restore",
        "--output",
        publishDirectory
    ], { cwd: projectDirectory, stdio: ["ignore", "pipe", "pipe"] });
    let output = "";
    child.stdout.on("data", chunk => { output += chunk; });
    child.stderr.on("data", chunk => { output += chunk; });
    const exitCode = await new Promise((resolve, reject) => {
        child.on("error", reject);
        child.on("exit", resolve);
    });
    await writeFile(`${artifactDirectory}publish.log`, output);
    assert.equal(exitCode, 0, `Gallery publish failed.\n${output}`);
}

async function startServer() {
    server = spawn(executable, [`${publishDirectory}Nebula.Gallery.dll`], {
        cwd: publishDirectory,
        env: {
            ...process.env,
            ASPNETCORE_ENVIRONMENT: "Production",
            ASPNETCORE_URLS: url,
            DOTNET_CLI_TELEMETRY_OPTOUT: "1"
        },
        stdio: ["ignore", "pipe", "pipe"]
    });
    server.stdout.on("data", chunk => serverLog.push(chunk.toString()));
    server.stderr.on("data", chunk => serverLog.push(chunk.toString()));

    for (let attempt = 0; attempt < 100; attempt++) {
        if (server.exitCode !== null) {
            throw new Error(`Gallery exited before startup.\n${serverLog.join("")}`);
        }
        try {
            const response = await fetch(url, { signal: AbortSignal.timeout(1000) });
            if (response.ok) {
                return;
            }
        } catch {
        }
        await delay(100);
    }
    throw new Error(`Gallery did not become ready.\n${serverLog.join("")}`);
}

async function stopServer() {
    if (server && server.exitCode === null) {
        server.kill();
        await Promise.race([once(server, "exit"), delay(3000)]);
    }
    await writeFile(`${artifactDirectory}server.log`, serverLog.join(""));
}

async function assertStyles(page, framework) {
    try {
        await page.waitForFunction(expected => {
            const nebula = document.getElementById("gallery-nebula-styles");
            const selected = document.getElementById("framework-select");
            return nebula?.getAttribute("href")?.includes(expected.asset) &&
                Array.from(document.styleSheets).some(sheet => sheet.href?.includes(expected.asset)) &&
                selected?.value === expected.id;
        }, framework);
    } catch (error) {
        const state = await page.evaluate(() => ({
            selected: document.getElementById("framework-select")?.value,
            links: Array.from(document.querySelectorAll("link[rel=stylesheet]")).map(link => ({
                id: link.id,
                href: link.getAttribute("href"),
                loaded: Array.from(document.styleSheets).includes(link.sheet)
            }))
        }));
        throw new Error(`Stylesheet state for ${framework.id}: ${JSON.stringify(state)}`, { cause: error });
    }
    const links = await page.evaluate(() => Array.from(document.querySelectorAll("link[rel=stylesheet]")).map(link => ({
        id: link.id,
        href: link.getAttribute("href")
    })));
    assert.equal(links.filter(link => link.id === "gallery-nebula-styles").length, 1);
    assert.equal(links.filter(link => link.id === "gallery-app-styles").length, 1);
    const frameworkLinks = links.filter(link => link.id === "gallery-framework-styles");
    if (framework.frameworkAsset) {
        assert.equal(frameworkLinks.length, 1);
        assert.ok(frameworkLinks[0].href.includes(framework.frameworkAsset));
    } else {
        assert.equal(frameworkLinks.length, 0);
    }
    for (const other of frameworks.filter(item => item.id !== framework.id)) {
        assert.ok(!links.some(link => link.href?.includes(other.asset)), `${other.asset} remained loaded for ${framework.id}`);
        if (other.frameworkAsset) {
            assert.ok(!links.some(link => link.href?.includes(other.frameworkAsset)), `${other.frameworkAsset} remained loaded for ${framework.id}`);
        }
    }
}

function contrastRatio(foreground, background) {
    function luminance(color) {
        const channels = color.match(/[\d.]+/g)?.slice(0, 3).map(value => Number(value) / 255);
        assert.equal(channels?.length, 3, `Unsupported color: ${color}`);
        const [red, green, blue] = channels.map(channel =>
            channel <= 0.04045 ? channel / 12.92 : ((channel + 0.055) / 1.055) ** 2.4);
        return 0.2126 * red + 0.7152 * green + 0.0722 * blue;
    }

    const foregroundLuminance = luminance(foreground);
    const backgroundLuminance = luminance(background);
    return (Math.max(foregroundLuminance, backgroundLuminance) + 0.05) /
        (Math.min(foregroundLuminance, backgroundLuminance) + 0.05);
}

async function assertParameterContrast(page, framework) {
    const samples = await page.locator(".gallery-parameter-table code").evaluateAll(elements => elements.map(element => {
        let current = element;
        let background = "rgb(255, 255, 255)";
        while (current) {
            const candidate = getComputedStyle(current).backgroundColor;
            if (candidate !== "transparent" && candidate !== "rgba(0, 0, 0, 0)") {
                background = candidate;
                break;
            }
            current = current.parentElement;
        }
        return {
            text: element.textContent,
            foreground: getComputedStyle(element).color,
            background
        };
    }));
    for (const sample of samples) {
        const ratio = contrastRatio(sample.foreground, sample.background);
        assert.ok(ratio >= 4.5,
            `${framework.id} parameter ${sample.text} has ${ratio.toFixed(2)}:1 contrast (${sample.foreground} on ${sample.background})`);
    }
}

async function exercise(page, slug) {
    switch (slug) {
        case "button": {
            const button = page.getByRole("button", { name: "Save changes", exact: true });
            await button.click();
            await page.waitForFunction(() => document.getElementById("button-click-count")?.textContent?.includes("1"));
            break;
        }
        case "checkbox":
            await page.getByLabel("Accept the terms and conditions").click();
            await page.waitForFunction(() => document.getElementById("checkbox-value")?.textContent?.includes("False"));
            break;
        case "disclosure":
            await page.getByRole("button", { name: "Shipping and returns" }).click();
            await page.waitForFunction(() => document.getElementById("disclosure-value")?.textContent?.includes("False"));
            break;
        case "modal":
            await page.getByRole("button", { name: "Edit customer", exact: true }).click();
            await page.getByRole("dialog", { name: "Edit customer" }).waitFor({ state: "visible" });
            await page.keyboard.press("Escape");
            await page.getByRole("dialog", { name: "Edit customer" }).waitFor({ state: "hidden" });
            break;
        case "navigation-link": {
            const href = await page.getByRole("link", { name: "Button documentation" }).getAttribute("href");
            assert.equal(href, "/components/button");
            break;
        }
        case "radio":
            await page.getByLabel("Professional", { exact: true }).click();
            await page.waitForFunction(() => document.getElementById("radio-value")?.textContent?.includes("pro"));
            break;
        case "select":
            await page.getByLabel("Theme", { exact: true }).selectOption("dark");
            await page.waitForFunction(() => document.getElementById("select-value")?.textContent?.includes("dark"));
            break;
        case "switch":
            await page.getByLabel("Email notifications").click();
            await page.waitForFunction(() => document.getElementById("switch-value")?.textContent?.includes("False"));
            break;
        case "tabs":
            await page.getByRole("tab", { name: "Billing" }).click();
            await page.waitForFunction(() => document.getElementById("tabs-value")?.textContent?.includes("2"));
            break;
        case "text-area":
            await page.getByLabel("Customer notes").fill("Browser verification notes");
            await page.waitForFunction(() => document.getElementById("text-area-value")?.textContent?.includes("Browser verification notes"));
            break;
        case "text-input":
            await page.getByLabel("Customer name").fill("Grace Hopper");
            await page.waitForFunction(() => document.getElementById("text-input-value")?.textContent?.includes("Grace Hopper"));
            break;
        case "tooltip": {
            const tooltip = page.locator("[data-nebula-component=tooltip][data-nebula-part=root]");
            await tooltip.focus();
            assert.ok(await tooltip.evaluate(element => element === document.activeElement));
            break;
        }
    }
}

try {
    await rm(artifactDirectory, { recursive: true, force: true });
    await mkdir(artifactDirectory, { recursive: true });
    await runPublish();
    await startServer();
    browser = await chromium.launch({ headless: true });
    const page = await browser.newPage({ viewport: { width: 1440, height: 1000 }, colorScheme: "dark" });
    const errors = [];
    page.on("pageerror", error => errors.push(error.message));
    page.on("console", message => {
        if (message.type() === "error") {
            errors.push(message.text());
        }
    });
    page.on("response", response => {
        if (response.status() >= 400) {
            errors.push(`${response.status()} ${response.url()}`);
        }
    });

    await page.goto(url);
    await page.waitForLoadState("networkidle");
    assert.equal(await page.locator(".gallery-component-card").count(), components.length);

    for (const framework of frameworks) {
        await page.locator("#framework-select").selectOption(framework.id);
        for (const [slug, name] of components) {
            await page.locator(`.gallery-nav-link[href="/components/${slug}"]`).click();
            await page.waitForFunction(expected => {
                return document.querySelector("h1")?.textContent === expected.name &&
                    document.querySelector(".gallery-preview")?.getAttribute("data-nebula-framework") === expected.id;
            }, { name, id: framework.id });
            await assertStyles(page, framework);
            assert.ok(await page.locator(".gallery-parameter-table tbody tr").count() > 0, `${name} has no documented parameters`);
            await assertParameterContrast(page, framework);
            if (slug === "button") {
                const classes = await page.getByRole("button", { name: "Save changes", exact: true }).getAttribute("class");
                for (const expectedClass of framework.buttonClasses) {
                    assert.ok(classes?.split(/\s+/).includes(expectedClass), `${framework.id} button is missing ${expectedClass}: ${classes}`);
                }
            }
            await exercise(page, slug);
            if (slug === "button") {
                await page.screenshot({ path: `${artifactDirectory}button-${framework.id}.png`, fullPage: true, animations: "disabled" });
            }
        }
    }

    const secondPage = await browser.newPage();
    await secondPage.goto(`${url}/components/button`);
    await secondPage.waitForLoadState("networkidle");
    assert.equal(await secondPage.locator("#framework-select").inputValue(), "plain");
    await secondPage.locator("#framework-select").selectOption("bootstrap");
    await secondPage.waitForFunction(() => document.querySelector(".gallery-preview")?.getAttribute("data-nebula-framework") === "bootstrap");
    assert.equal(await page.locator("#framework-select").inputValue(), "bulma");
    await secondPage.close();

    const mobile = await browser.newPage({ viewport: { width: 390, height: 844 } });
    await mobile.goto(url);
    await mobile.waitForLoadState("networkidle");
    assert.ok(await mobile.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth + 1), "Mobile overview overflows horizontally");
    await mobile.screenshot({ path: `${artifactDirectory}mobile-overview.png`, fullPage: true, animations: "disabled" });
    await mobile.close();

    assert.deepEqual(errors, [], `Browser errors:\n${errors.join("\n")}`);
    console.log(`Verified ${frameworks.length * components.length} component/framework pages, live interactions, responsive layout, and circuit isolation.`);
    console.log(`Artifacts: ${artifactDirectory}`);
} finally {
    if (browser) {
        await browser.close();
    }
    await stopServer();
}
