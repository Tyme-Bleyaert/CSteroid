import assert from "node:assert/strict";
import { createServer } from "node:http";
import { readFile, stat, writeFile } from "node:fs/promises";
import path from "node:path";
import { fileURLToPath } from "node:url";
import { chromium } from "playwright";

const repositoryRoot = fileURLToPath(new URL("../../../../", import.meta.url));
const artifactDirectory = path.join(repositoryRoot, "artifacts", "nebula-m6", "publish-size");
const webRoot = path.join(artifactDirectory, "nebula", "publish", "wwwroot");
const contentTypes = new Map([
    [".css", "text/css; charset=utf-8"],
    [".dat", "application/octet-stream"],
    [".html", "text/html; charset=utf-8"],
    [".js", "text/javascript; charset=utf-8"],
    [".json", "application/json; charset=utf-8"],
    [".wasm", "application/wasm"]
]);

async function resolveRequest(requestUrl) {
    const pathname = decodeURIComponent(new URL(requestUrl, "http://127.0.0.1").pathname);
    const relativePath = pathname === "/" ? "index.html" : pathname.slice(1);
    const sourcePath = path.resolve(webRoot, relativePath);
    if (sourcePath !== webRoot && !sourcePath.startsWith(webRoot + path.sep)) {
        return null;
    }

    try {
        if (!(await stat(sourcePath)).isFile()) {
            return null;
        }
        return sourcePath;
    }
    catch {
        return null;
    }
}

async function startServer() {
    const serverErrors = [];
    const server = createServer(async (request, response) => {
        try {
            const sourcePath = await resolveRequest(request.url ?? "/");
            if (!sourcePath) {
                response.writeHead(404);
                response.end("Not found");
                return;
            }

            let filePath = sourcePath;
            let contentEncoding;
            const acceptedEncodings = request.headers["accept-encoding"] ?? "";
            if (acceptedEncodings.includes("br")) {
                try {
                    await stat(sourcePath + ".br");
                    filePath = sourcePath + ".br";
                    contentEncoding = "br";
                }
                catch {
                }
            }
            if (!contentEncoding && acceptedEncodings.includes("gzip")) {
                try {
                    await stat(sourcePath + ".gz");
                    filePath = sourcePath + ".gz";
                    contentEncoding = "gzip";
                }
                catch {
                }
            }

            const content = await readFile(filePath);
            response.writeHead(200, {
                "Content-Type": contentTypes.get(path.extname(sourcePath)) ?? "application/octet-stream",
                "Content-Length": content.length,
                ...(contentEncoding ? { "Content-Encoding": contentEncoding, "Vary": "Accept-Encoding" } : {})
            });
            response.end(content);
        }
        catch (error) {
            serverErrors.push(error.message);
            response.writeHead(500);
            response.end("Server error");
        }
    });
    await new Promise((resolve, reject) => {
        server.once("error", reject);
        server.listen(0, "127.0.0.1", resolve);
    });
    const address = server.address();
    assert.ok(address && typeof address === "object");
    return {
        url: `http://127.0.0.1:${address.port}`,
        errors: serverErrors,
        close: () => new Promise((resolve, reject) => server.close(error => error ? reject(error) : resolve()))
    };
}

async function main() {
    const server = await startServer();
    let browser;
    const errors = [];
    const failedResponses = [];
    const nebulaResponses = [];
    try {
        browser = await chromium.launch({ headless: true });
        const page = await browser.newPage();
        page.on("pageerror", error => errors.push(error.message));
        page.on("console", message => {
            if (message.type() === "error") {
                errors.push(message.text());
            }
        });
        page.on("response", response => {
            if (response.status() >= 400) {
                failedResponses.push(`${response.status()} ${response.url()}`);
            }
            if (response.url().includes("/_content/CSteroid.Nebula/")) {
                nebulaResponses.push({ status: response.status(), url: response.url() });
            }
        });

        await page.goto(server.url, { waitUntil: "networkidle" });
        assert.equal(await page.locator("head link[href$='/css/nebula.plain.css']").count(), 1);
        await page.getByRole("button", { name: "Press me" }).click();
        assert.equal(await page.locator("#click-count").textContent(), "1");
        await page.getByRole("button", { name: "Open modal" }).click();
        await page.getByRole("dialog", { name: "Modal" }).waitFor();
        assert.equal(await page.locator("#modal-state").textContent(), "True");
        await page.waitForFunction(() => document.activeElement?.getAttribute("data-nebula-part") === "dialog");
        await page.keyboard.press("Escape");
        await page.locator("[data-nebula-component='modal'][data-nebula-part='root']").waitFor({ state: "hidden" });
        assert.equal(await page.locator("#modal-state").textContent(), "False");
        assert.equal(await page.getByRole("link", { name: "Home" }).getAttribute("href"), "/");
        assert.ok(nebulaResponses.some(response => response.status === 200 && response.url.endsWith("/css/nebula.plain.css")));
        assert.deepEqual(failedResponses, []);
        assert.deepEqual(errors, []);
        assert.deepEqual(server.errors, []);

        const report = {
            schemaVersion: 1,
            browser: "chromium",
            result: "PASS",
            buttonClicks: 1,
            modalOpenedClosed: true,
            stylesheetInHead: true,
            nebulaResponses,
            failedResponses,
            errors,
            serverErrors: server.errors
        };
        await writeFile(
            path.join(artifactDirectory, "browser-report.json"),
            JSON.stringify(report, null, 2) + "\n",
            "utf8");
        console.log("PASS trimmed WebAssembly publish rendered, handled a click, and opened and closed the modal.");
    }
    catch (error) {
        console.error(JSON.stringify({ errors, failedResponses, nebulaResponses, serverErrors: server.errors }, null, 2));
        throw error;
    }
    finally {
        if (browser) {
            await browser.close();
        }
        await server.close();
    }
}

main().catch(error => {
    console.error(error);
    process.exitCode = 1;
});
