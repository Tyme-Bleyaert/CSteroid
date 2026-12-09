import { copyFile, mkdir } from "node:fs/promises";

const frameworks = [
    { name: "bootstrap", source: "bootstrap/dist/css/bootstrap.min.css" },
    { name: "bulma", source: "bulma/css/bulma.min.css" }
];

for (const framework of frameworks) {
    const output = new URL(`../wwwroot/${framework.name}/`, import.meta.url);
    await mkdir(output, { recursive: true });
    await copyFile(
        new URL(`../node_modules/${framework.source}`, import.meta.url),
        new URL(`${framework.name}.min.css`, output));
}
