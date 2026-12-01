const { exec } = require('child_process');
const { readFile, writeFile, copyFile, mkdir, readdir, rm } =
  require('fs').promises;
const { existsSync } = require('fs');
const { join, relative } = require('path');
const util = require('util');
const { marked } = require('marked');
const execPromise = util.promisify(exec);

const generatedDataDir = './src/data/generated';

async function emptyDirectory(dir: string): Promise<void> {
  try {
    await rm(dir, { recursive: true });
  } catch {}

  await mkdir(dir, { recursive: true });
}

function extractApiDescription(
  content: string,
  unescapedTitle: string,
): string {
  const namespaceMatch = content.match(/^Namespace:\s*(.+)$/m);
  const namespace = namespaceMatch
    ? namespaceMatch[1].trim()
    : 'Riok.Mapperly.Abstractions';

  const summaryMatch = content.match(/^Namespace:[^\n]*\n+([\s\S]*?)\n```/m);
  if (summaryMatch) {
    const cleaned = summaryMatch[1]
      .replace(/\[([^\]]+)\]\([^)]+\)/g, '$1')
      .replace(/<[^>]+>/g, '')
      .replace(/`/g, '')
      .replace(/\s+/g, ' ')
      .trim();
    if (cleaned.length > 0) {
      return `${unescapedTitle} (${namespace}): ${cleaned}`;
    }
  }

  return `API reference for ${unescapedTitle} in ${namespace} for Mapperly.`;
}

function escapeYamlString(value: string): string {
  return JSON.stringify(value);
}

async function buildApiDocs(): Promise<void> {
  const targetDir = './docs/api';
  const dll =
    '../artifacts/bin/Riok.Mapperly.Abstractions/debug/Riok.Mapperly.Abstractions.dll';

  // clean target directory
  await emptyDirectory(targetDir);

  // use xmldoc2md to convert the dotnet xml documentation to markdown
  await execPromise('dotnet tool restore');
  await execPromise(
    `dotnet xmldoc2md ${dll} --member-accessibility-level public --output ${targetDir}`,
  );

  // we instead use the docusaurus generated index
  await rm(join(targetDir, 'index.md'));

  const fileNames = await readdir(targetDir);
  for (const fileName of fileNames) {
    const filePath = join(targetDir, fileName);

    let content = await readFile(filePath, 'utf-8');

    // this replacement is required due to jsx limitations
    content = content.replace(/<br>/g, '<br />');

    // replace local System.*Attribute with MS docs links
    // these are generated as local references since source-generated polyfills are used instead of references
    // but xmldoc2md doesn't include these
    content = content.replace(
      /\.\/system\.(.*?)attribute\.md/g,
      'https://learn.microsoft.com/en-us/dotnet/api/system.$1attribute',
    );

    // add front matter to specify non-escaped title and description
    // as only < and > are the encoded chars, use replace instead of using a decode dependency
    const title = content.match(/# (.*)/)[1];
    const unescapedTitle = title.replace('&lt;', '<').replace('&gt;', '>');
    const description = extractApiDescription(content, unescapedTitle);
    content = `---\ntitle: ${escapeYamlString(unescapedTitle)}\ndescription: ${escapeYamlString(description)}\n---\n\n${content}`;

    await writeFile(filePath, content);
  }
}

async function buildAnalyzerRulesData(): Promise<void> {
  // extract analyzer rules from AnalyzerReleases.Shipped.md and write to a json file
  const targetFile = join(generatedDataDir, 'analyzer-rules.json');
  const sourceFile = '../src/Riok.Mapperly/AnalyzerReleases.Shipped.md';
  const analyzerDiagnosticsDocsDir =
    './docs/configuration/analyzer-diagnostics';

  let rules = {};
  let removingRules = true;
  const walkTokens = (token) => {
    if (token.type === 'heading' && token.depth === 3) {
      removingRules = token.text === 'Removed Rules';
      return token;
    }

    if (token.type !== 'table') {
      return token;
    }

    for (const row of token.rows) {
      const id = row[0].text;
      if (removingRules) {
        delete rules[id];
        continue;
      }

      rules[id] = {
        id,
        category: row[1].text,
        severity: row[2].text,
        notes: row[3].text,
        hasDocumentation: existsSync(
          join(analyzerDiagnosticsDocsDir, `${id}.mdx`),
        ),
      };
    }

    return token;
  };
  marked.use({ walkTokens });

  const analyzersMd = await readFile(sourceFile);
  marked.parse(analyzersMd.toString());
  await writeFile(
    targetFile,
    JSON.stringify(Object.values(rules), undefined, '  '),
  );
}

async function buildSamples(): Promise<void> {
  const targetDir = join(generatedDataDir, 'samples');
  await mkdir(targetDir);

  // Copy generated mapper to target dir
  const generatedMapperFile =
    '../artifacts/obj/Riok.Mapperly.Sample/debug/generated/Riok.Mapperly/Riok.Mapperly.MapperGenerator/CarMapper.g.cs';
  await copyFile(generatedMapperFile, join(targetDir, 'CarMapper.g.cs'));

  // Copy sample project files to target dir
  const sampleProject = '../samples/Riok.Mapperly.Sample';
  const projectFilesToCopy = ['CarMapper.cs', 'Car.cs', 'CarDto.cs'];
  for (const file of projectFilesToCopy) {
    await copyFile(join(sampleProject, file), join(targetDir, file));
  }
}

interface DocEntry {
  relativePath: string;
  url: string;
  title: string;
  description: string;
  sidebarPosition: number;
  body: string;
}

function parseFrontMatter(raw: string): {
  frontMatter: Record<string, string>;
  body: string;
} {
  const normalized = raw.replace(/^\uFEFF/, '');
  const match = normalized.match(/^---\r?\n([\s\S]*?)\r?\n---\r?\n?([\s\S]*)$/);
  if (!match) {
    return { frontMatter: {}, body: normalized };
  }

  const frontMatter: Record<string, string> = {};
  for (const line of match[1].split(/\r?\n/)) {
    const sepIndex = line.indexOf(':');
    if (sepIndex === -1) {
      continue;
    }

    const key = line.slice(0, sepIndex).trim();
    let value = line.slice(sepIndex + 1).trim();
    if (
      (value.startsWith('"') && value.endsWith('"')) ||
      (value.startsWith("'") && value.endsWith("'"))
    ) {
      value = value.slice(1, -1);
    }

    frontMatter[key] = value;
  }

  return { frontMatter, body: match[2] };
}

function extractTitle(
  frontMatter: Record<string, string>,
  body: string,
  fallback: string,
): string {
  if (frontMatter.title) {
    return frontMatter.title;
  }

  const headingMatch = body.match(/^#\s+(.+?)(?:\s*\{#[^}]+\})?\s*$/m);
  if (headingMatch) {
    return headingMatch[1].replace(/`/g, '').trim();
  }

  return fallback;
}

function toDocUrl(baseUrl: string, relativePath: string): string {
  const withoutExt = relativePath
    .replace(/\\/g, '/')
    .replace(/\.(md|mdx)$/i, '');
  const route =
    withoutExt === 'index'
      ? ''
      : withoutExt.endsWith('/index')
        ? withoutExt.slice(0, -'/index'.length)
        : withoutExt;
  return new URL(`docs/${route}/`, baseUrl).toString();
}

function cleanMdxForLlms(body: string): string {
  return body
    .replace(/^import\s+[\s\S]*?from\s+['"][^'"]+['"];?\s*$/gm, '')
    .replace(/<!--[\s\S]*?-->/g, '')
    .replace(/<TabItem\b[^>]*label=['"]([^'"]+)['"][^>]*>/g, '\n#### $1\n')
    .replace(/<\/?(?:Tabs|TabItem|Conditional)\b[^>]*>/g, '')
    .replace(
      /<AnalyzerRules\s*\/>/g,
      '_See the analyzer diagnostics table on the website._',
    )
    .replace(/\n{3,}/g, '\n\n')
    .trim();
}

async function collectDocs(
  dir: string,
  baseUrl: string,
  rootDir = dir,
): Promise<DocEntry[]> {
  const entries = await readdir(dir, { withFileTypes: true });
  const results: DocEntry[] = [];

  for (const entry of entries) {
    const fullPath = join(dir, entry.name);
    if (entry.isDirectory()) {
      results.push(...(await collectDocs(fullPath, baseUrl, rootDir)));
      continue;
    }

    if (!entry.name.endsWith('.md') && !entry.name.endsWith('.mdx')) {
      continue;
    }

    const relativePath = relative(rootDir, fullPath).replace(/\\/g, '/');
    const raw = await readFile(fullPath, 'utf-8');
    const { frontMatter, body } = parseFrontMatter(raw);
    const title = extractTitle(
      frontMatter,
      body,
      entry.name.replace(/\.(md|mdx)$/i, ''),
    );
    const sidebarPosition = frontMatter.sidebar_position
      ? Number(frontMatter.sidebar_position)
      : Number.MAX_SAFE_INTEGER;

    results.push({
      relativePath,
      url: toDocUrl(baseUrl, relativePath),
      title,
      description: frontMatter.description || '',
      sidebarPosition: Number.isNaN(sidebarPosition)
        ? Number.MAX_SAFE_INTEGER
        : sidebarPosition,
      body: cleanMdxForLlms(body),
    });
  }

  return results;
}

function sortDocs(docs: DocEntry[]): DocEntry[] {
  return [...docs].sort((a, b) => {
    if (a.sidebarPosition !== b.sidebarPosition) {
      return a.sidebarPosition - b.sidebarPosition;
    }

    return a.title.localeCompare(b.title);
  });
}

function formatLlmsSection(heading: string, docs: DocEntry[]): string {
  if (docs.length === 0) {
    return '';
  }

  const lines = docs.map((doc) =>
    doc.description
      ? `- [${doc.title}](${doc.url}): ${doc.description}`
      : `- [${doc.title}](${doc.url})`,
  );
  return `## ${heading}\n\n${lines.join('\n')}\n`;
}

async function buildLlmsTxt(): Promise<void> {
  const config = await require('./docusaurus.config.js')();
  const baseUrl = config.url.endsWith('/') ? config.url : `${config.url}/`;
  const allDocs = await collectDocs('./docs', baseUrl);

  const gettingStarted = sortDocs(
    allDocs.filter(
      (d) =>
        d.relativePath === 'intro.md' ||
        d.relativePath.startsWith('getting-started/'),
    ),
  );
  const configuration = sortDocs(
    allDocs.filter(
      (d) =>
        d.relativePath.startsWith('configuration/') &&
        !d.relativePath.startsWith('configuration/analyzer-diagnostics/'),
    ),
  );
  const diagnostics = sortDocs(
    allDocs.filter((d) =>
      d.relativePath.startsWith('configuration/analyzer-diagnostics/'),
    ),
  );
  const upgrading = sortDocs(
    allDocs.filter((d) => d.relativePath.startsWith('breaking-changes/')),
  );
  const api = sortDocs(
    allDocs.filter((d) => d.relativePath.startsWith('api/')),
  );
  const contributing = sortDocs(
    allDocs.filter((d) => d.relativePath.startsWith('contributing/')),
  );

  const llmsFullUrl = new URL('llms-full.txt', baseUrl).toString();
  const sections = [
    formatLlmsSection('Getting started', gettingStarted),
    formatLlmsSection('Usage and configuration', configuration),
    formatLlmsSection('Analyzer diagnostics', diagnostics),
    formatLlmsSection('Upgrading', upgrading),
    formatLlmsSection('API reference', api),
    formatLlmsSection('Optional', contributing),
  ].filter(Boolean);

  const llmsTxt = [
    '# Mapperly',
    '',
    '> Mapperly is a .NET Roslyn source generator for compile-time object-to-object mapping in C#. It emits readable, debuggable mapping code at build time with no runtime reflection, no runtime dependency, Native AOT and trimming compatibility, and compile-time diagnostics when models drift.',
    '',
    `- Website: ${baseUrl}`,
    '- NuGet: https://www.nuget.org/packages/Riok.Mapperly',
    '- GitHub: https://github.com/riok/mapperly',
    `- Complete documentation in a single file: [llms-full.txt](${llmsFullUrl})`,
    '',
    ...sections,
  ]
    .join('\n')
    .trimEnd();

  await writeFile('static/llms.txt', `${llmsTxt}\n`);

  const coreDocs = [
    ...gettingStarted,
    ...configuration,
    ...diagnostics,
    ...upgrading,
  ];
  const llmsFull = [
    '# Mapperly Documentation',
    '',
    '> Complete user documentation for Mapperly (Riok.Mapperly), a .NET Roslyn source generator for compile-time object-to-object mapping in C#.',
    '',
    `Source: ${baseUrl}`,
    '',
    ...coreDocs.map(
      (doc) => `---\n\n<!-- Source: ${doc.url} -->\n\n${doc.body}\n`,
    ),
  ].join('\n');

  await writeFile('static/llms-full.txt', `${llmsFull.trimEnd()}\n`);
}

async function buildRobotsTxt(): Promise<void> {
  const targetFile = 'static/robots.txt';
  const config = await require('./docusaurus.config.js')();
  const baseUrl = config.url.endsWith('/') ? config.url : `${config.url}/`;
  const sitemapUrl = new URL('sitemap.xml', baseUrl).toString();
  const content =
    process.env.ENVIRONMENT === 'next'
      ? 'User-agent: *\nDisallow: /\n'
      : `User-agent: *\n\nSitemap: ${sitemapUrl}\n`;
  await writeFile(targetFile, content);
}

(async () => {
  await emptyDirectory(generatedDataDir);
  await buildApiDocs();
  await buildAnalyzerRulesData();
  await buildSamples();
  await buildRobotsTxt();
  await buildLlmsTxt();
})();
