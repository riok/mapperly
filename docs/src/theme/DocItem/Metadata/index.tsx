import React from 'react';
import { JSX } from 'react';
import Head from '@docusaurus/Head';
import {
  useDoc,
  useSidebarBreadcrumbs,
} from '@docusaurus/plugin-content-docs/client';
import useDocusaurusContext from '@docusaurus/useDocusaurusContext';
import Metadata from '@theme-original/DocItem/Metadata';

type StructuredDataType = 'TechArticle' | 'APIReference';

function getStructuredDataType(
  breadcrumbs: ReturnType<typeof useSidebarBreadcrumbs>,
): StructuredDataType | null {
  if (!breadcrumbs) {
    return null;
  }

  for (let i = breadcrumbs.length - 1; i >= 0; i--) {
    const customProps = breadcrumbs[i].customProps;
    if (customProps && 'structuredDataType' in customProps) {
      const value = customProps.structuredDataType;
      return value === 'TechArticle' || value === 'APIReference' ? value : null;
    }
  }

  return null;
}

export default function DocItemMetadataWrapper(): JSX.Element {
  const { metadata } = useDoc();
  const breadcrumbs = useSidebarBreadcrumbs();
  const { siteConfig } = useDocusaurusContext();

  const structuredDataType = getStructuredDataType(breadcrumbs);
  if (!structuredDataType) {
    return <Metadata />;
  }

  const homepageUrl = new URL(siteConfig.baseUrl, siteConfig.url).toString();
  const docUrl = new URL(
    metadata.permalink.replace(/^\//, ''),
    siteConfig.url.endsWith('/') ? siteConfig.url : `${siteConfig.url}/`,
  ).toString();

  const organization = {
    '@type': 'Organization',
    '@id': `${homepageUrl}#organization`,
    name: 'riok GmbH',
    url: 'https://riok.ch/',
  };

  const structuredData = {
    '@context': 'https://schema.org',
    '@type': structuredDataType,
    headline: metadata.title,
    ...(metadata.description ? { description: metadata.description } : {}),
    url: docUrl,
    inLanguage: 'en',
    ...(structuredDataType === 'APIReference'
      ? { targetPlatform: '.NET' }
      : {}),
    author: organization,
    publisher: organization,
    about: {
      '@type': 'SoftwareSourceCode',
      '@id': `${homepageUrl}#software`,
      name: 'Mapperly',
      url: homepageUrl,
    },
    isPartOf: {
      '@type': 'WebSite',
      '@id': `${homepageUrl}#website`,
      name: 'Mapperly',
      url: homepageUrl,
    },
  };

  return (
    <>
      <Metadata />
      <Head>
        <script type="application/ld+json">
          {JSON.stringify(structuredData)}
        </script>
      </Head>
    </>
  );
}
