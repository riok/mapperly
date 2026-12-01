// @ts-check
/** @typedef {import('@docusaurus/types').Config} Config */

const { themes } = require('prism-react-renderer');

const mapperlyVersion = process.env.MAPPERLY_VERSION || '0.0.1-dev';
const environment = process.env.ENVIRONMENT || 'local';

/** @type {import('./src/custom-fields').CustomFields} */
const customFields = {
  mapperlyVersion,
  environment: {
    name: environment,
    stable: environment === 'stable',
    next: environment === 'next',
    local: environment === 'local',
  },
};

async function createConfig() {
  const rehypeFaq = (await import('./src/plugins/rehype/rehype-faq/index.js'))
    .default;

  const url = process.env.DOCUSAURUS_URL || 'https://mapperly.riok.app';
  const baseUrl = process.env.DOCUSAURUS_BASE_URL || '/';
  const llmsTxtUrl = new URL(
    'llms.txt',
    new URL(baseUrl, url.endsWith('/') ? url : `${url}/`),
  ).toString();

  /** @type {Config} */
  return {
    customFields,
    title: 'Mapperly',
    tagline:
      'A .NET source generator for generating object mappings. No runtime reflection.',
    url,
    baseUrl,
    trailingSlash: true,
    favicon: 'img/logo.svg',
    organizationName: 'riok',
    projectName: 'mapperly',
    headTags: [
      {
        tagName: 'link',
        attributes: {
          rel: 'alternate',
          type: 'text/plain',
          href: llmsTxtUrl,
          title: 'LLMs.txt',
        },
      },
    ],
    markdown: {
      hooks: {
        onBrokenMarkdownLinks: 'throw',
        onBrokenMarkdownImages: 'throw',
      },
    },
    i18n: {
      defaultLocale: 'en',
      locales: ['en'],
    },
    presets: [
      [
        'classic',
        /** @type {import('@docusaurus/preset-classic').Options} */
        ({
          blog: false,
          docs: {
            sidebarPath: require.resolve('./sidebars.js'),
            rehypePlugins: [rehypeFaq],
          },
          sitemap: {
            changefreq: null,
            createSitemapItems: async (params) => {
              const items = await params.defaultCreateSitemapItems(params);
              return items.map((item) =>
                new URL(item.url).pathname.startsWith('/docs/api/')
                  ? { ...item, priority: 0.1 }
                  : item,
              );
            },
            ignorePatterns: ['/search/**'],
            lastmod: 'date',
          },
          theme: {
            customCss: require.resolve('./src/css/custom.css'),
          },
        }),
      ],
    ],

    themeConfig:
      /** @type {import('@docusaurus/preset-classic').ThemeConfig} */
      ({
        image: 'img/logo.png',
        metadata: [
          {
            name: 'keywords',
            content:
              'Mapperly, .NET, C#, object mapper, source generator, Roslyn, compile-time mapping, Native AOT, AutoMapper alternative, dotnet',
          },
          {
            property: 'og:type',
            content: 'website',
          },
          {
            property: 'og:site_name',
            content: 'Mapperly',
          },
        ],
        colorMode: {
          disableSwitch: true,
        },
        navbar: {
          title: 'Mapperly',
          logo: {
            alt: 'Mapperly Logo',
            src: 'img/logo.svg',
          },
          items: [
            {
              type: 'doc',
              docId: 'intro',
              position: 'left',
              label: 'Documentation',
            },
            {
              type: 'doc',
              docId: '/category/api',
              position: 'left',
              label: 'API',
            },
            {
              type: 'doc',
              docId: 'contributing/index',
              position: 'left',
              label: 'Contributing',
            },
            {
              type: 'custom-coffeeNavbarItem',
              position: 'right',
            },
            {
              type: 'custom-versionsNavbarItem',
              position: 'right',
            },
            {
              href: 'https://github.com/riok/mapperly',
              className: 'headerGithubLink',
              'aria-label': 'GitHub repository',
              position: 'right',
            },
          ],
        },
        footer: {
          style: 'dark',
          logo: {
            alt: 'riok Logo',
            src: '/img/riok-logo-grayscale.svg',
            href: 'https://riok.ch',
            width: '180px',
          },
          copyright:
            'Mapperly is an open source project of <a href="https://riok.ch">riok</a>.',
          links: [
            {
              title: 'Docs',
              items: [
                {
                  label: 'Introduction',
                  to: '/docs/intro',
                },
                {
                  label: 'Installation',
                  to: '/docs/getting-started/installation',
                },
                {
                  label: 'Configuration',
                  to: '/docs/category/usage-and-configuration',
                },
              ],
            },
            {
              title: 'Community',
              items: [
                {
                  label: 'Q&A',
                  href: 'https://github.com/riok/mapperly/discussions',
                },
                {
                  label: 'Open an issue',
                  href: 'https://github.com/riok/mapperly/issues/new/choose',
                },
                {
                  label: 'Contributing',
                  to: '/docs/contributing',
                },
              ],
            },
            {
              title: 'More',
              items: [
                {
                  label: 'GitHub Repository',
                  href: 'https://github.com/riok/mapperly',
                },
                {
                  label: 'NuGet',
                  href: 'https://www.nuget.org/packages/Riok.Mapperly',
                },
                {
                  label: 'Releases',
                  href: 'https://github.com/riok/mapperly/releases',
                },
              ],
            },
            {
              title: 'Legal',
              items: [
                {
                  label: 'License',
                  href: 'https://github.com/riok/mapperly/blob/main/LICENSE',
                },
              ],
            },
          ],
        },
        prism: {
          theme: themes.github,
          darkTheme: themes.dracula,
          additionalLanguages: ['csharp', 'powershell', 'editorconfig', 'bash'],
        },
      }),
    plugins: [
      [
        '@docusaurus/plugin-ideal-image',
        /** @type {import('@docusaurus/plugin-ideal-image').PluginOptions} */
        ({
          max: 1600,
          min: 400,
          // Use false to debug, but it incurs huge perf costs
          disableInDev: true,
        }),
      ],
      '@easyops-cn/docusaurus-search-local',
    ],
  };
}

module.exports = createConfig;
