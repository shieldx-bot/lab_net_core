---
name: EPU Academic Portal
colors:
  surface: '#f9f9ff'
  surface-dim: '#cfdaf1'
  surface-bright: '#f9f9ff'
  surface-container-lowest: '#ffffff'
  surface-container-low: '#f0f3ff'
  surface-container: '#e7eeff'
  surface-container-high: '#dee8ff'
  surface-container-highest: '#d8e3fa'
  on-surface: '#111c2c'
  on-surface-variant: '#43474e'
  inverse-surface: '#263142'
  inverse-on-surface: '#ebf1ff'
  outline: '#74777f'
  outline-variant: '#c4c6cf'
  surface-tint: '#455f88'
  primary: '#002045'
  on-primary: '#ffffff'
  primary-container: '#1a365d'
  on-primary-container: '#86a0cd'
  inverse-primary: '#adc7f7'
  secondary: '#b52426'
  on-secondary: '#ffffff'
  secondary-container: '#ff5a55'
  on-secondary-container: '#600008'
  tertiary: '#3b1500'
  on-tertiary: '#ffffff'
  tertiary-container: '#5d2500'
  on-tertiary-container: '#f57d32'
  error: '#ba1a1a'
  on-error: '#ffffff'
  error-container: '#ffdad6'
  on-error-container: '#93000a'
  primary-fixed: '#d6e3ff'
  primary-fixed-dim: '#adc7f7'
  on-primary-fixed: '#001b3c'
  on-primary-fixed-variant: '#2d476f'
  secondary-fixed: '#ffdad6'
  secondary-fixed-dim: '#ffb3ad'
  on-secondary-fixed: '#410003'
  on-secondary-fixed-variant: '#920212'
  tertiary-fixed: '#ffdbca'
  tertiary-fixed-dim: '#ffb68f'
  on-tertiary-fixed: '#331100'
  on-tertiary-fixed-variant: '#773200'
  background: '#f9f9ff'
  on-background: '#111c2c'
  surface-variant: '#d8e3fa'
typography:
  display:
    fontFamily: Inter
    fontSize: 32px
    fontWeight: '700'
    lineHeight: 40px
    letterSpacing: -0.02em
  headline-lg:
    fontFamily: Inter
    fontSize: 24px
    fontWeight: '700'
    lineHeight: 32px
    letterSpacing: -0.015em
  headline-md:
    fontFamily: Inter
    fontSize: 20px
    fontWeight: '600'
    lineHeight: 28px
    letterSpacing: -0.01em
  headline-sm:
    fontFamily: Inter
    fontSize: 16px
    fontWeight: '600'
    lineHeight: 24px
    letterSpacing: 0em
  body-lg:
    fontFamily: Inter
    fontSize: 15px
    fontWeight: '400'
    lineHeight: 24px
    letterSpacing: 0em
  body-md:
    fontFamily: Inter
    fontSize: 13px
    fontWeight: '400'
    lineHeight: 20px
    letterSpacing: 0em
  body-sm:
    fontFamily: Inter
    fontSize: 12px
    fontWeight: '400'
    lineHeight: 16px
    letterSpacing: 0.01em
  label-lg:
    fontFamily: Inter
    fontSize: 13px
    fontWeight: '600'
    lineHeight: 18px
    letterSpacing: 0.02em
  label-md:
    fontFamily: Inter
    fontSize: 11px
    fontWeight: '600'
    lineHeight: 16px
    letterSpacing: 0.03em
  label-sm:
    fontFamily: Inter
    fontSize: 10px
    fontWeight: '700'
    lineHeight: 12px
    letterSpacing: 0.04em
  mono-data:
    fontFamily: JetBrains Mono
    fontSize: 12px
    fontWeight: '500'
    lineHeight: 16px
    letterSpacing: -0.01em
  mono-badge:
    fontFamily: JetBrains Mono
    fontSize: 11px
    fontWeight: '700'
    lineHeight: 14px
    letterSpacing: 0.02em
rounded:
  sm: 0.125rem
  DEFAULT: 0.25rem
  md: 0.375rem
  lg: 0.5rem
  xl: 0.75rem
  full: 9999px
spacing:
  gutter: 1rem
  margin: 1.5rem
  space-xs: 0.25rem
  space-sm: 0.5rem
  space-md: 1rem
  space-lg: 1.5rem
  space-xl: 2rem
---

## Brand & Style

This design system serves faculty members, scientific researchers, laboratory directors, and academic evaluators at Electric Power University (Đại học Điện Lực). The interface balances institutional prestige with the precision demanded by technical and engineering disciplines.

The visual style is **Corporate / Modern** underpinned by an engineering-grade technical rigor:
- **Tone:** Authoritative, empirical, distraction-free, and meticulously structured.
- **Visual Weight:** Solid, dense data presentation prioritizing legibility, bibliographic scanning, and rapid data entry over decorative flourishes.
- **Contrast:** Strict WCAG 2.1 AAA compliance across all critical metadata, verification badges, and metric counters.
- **Spatial Logic:** Strict alignment along an 8pt coordinate system, utilizing fine borders, clear hierarchical stratification, and crisp typography to anchor complex scientific tables and dossier reviews.

## Colors

The palette grounds the academic platform in formal institutional heritage while establishing distinct functional codes for publication ranks, scientific indices, and peer review statuses.

### Core Swatches
- **Primary Navy (`#1A365D`):** Applied to primary navigation frames, dominant page headers, primary operational buttons, and high-level structural groupings.
- **Secondary Academic Red (`#C53030`):** Represents institutional authority, critical operational triggers, active notifications, and urgent submission reviews.
- **Tertiary Accent Amber (`#DD6B20`):** Applied to pending reviews, project revisions, highlight markers, and mid-level progress indicators.
- **Neutral Surface Foundations:**
  - Canvas Base: `#F7FAFC`
  - Structural Canvas / Secondary Surface: `#EDF2F7`
  - Border Substrate: `#E2E8F0`
  - Elevated Container White: `#FFFFFF`
  - Neutral Body Slate: `#2D3748`
  - Secondary Metadata Text: `#4A5568`

### Quartile Badges & Scientific Metrics (WCAG 2.1 AAA Compliant)
Specific academic classifications use high-contrast tint-and-solid pairings (contrast ratio ≥ 7.0:1 on background surfaces):
- **Q1 Publications (`#821A1A`):** Deep Crimson. Used on light red tint (`#FFF5F5`) with a solid `#821A1A` border or as a solid fill with `#FFFFFF` glyphs (`[⯁ Q1]`).
- **Q2 Publications (`#1E4E8C`):** Deep Cobalt. Used on light blue tint (`#EBF8FF`) with a solid `#1E4E8C` border or as a solid fill with `#FFFFFF` glyphs (`[★ Q2]`).
- **Q3 Publications (`#1C6944`):** Deep Forest Jade. Used on light mint tint (`#F0FFF4`) with a solid `#1C6944` border or as a solid fill with `#FFFFFF` glyphs (`[● Q3]`).
- **Q4 Publications (`#3D4852`):** Technical Charcoal. Used on light neutral tint (`#EDF2F7`) with a solid `#3D4852` border or as a solid fill with `#FFFFFF` glyphs (`[■ Q4]`).

## Typography

The type system prioritizes structural stability and numerical clarity for dense tabular workspaces, author citation lists, grant budgets, and Scopus/WoS metrics.

- **Primary Interface (Inter):** Leveraged for all editorial headlines, structured field inputs, bibliographic entries, and body copy. Features high x-height, distinguished letterforms (e.g., distinguishing capital `I`, lower `l`, and digit `1`), and balanced tabular lining numbers for alignment in dense dossiers.
- **Scientific & Metric Data (JetBrains Mono):** Dedicated to Quartile Badges, Scopus Author IDs, ORCIDs, DOIs, ISSN numbers, formulaic parameters, and scientific project ledger balances.

### Type Hierarchy Directives
- Bibliographic entries pair `body-md` (Inter 13px/20px) for titles and abstract extracts with `mono-data` (JetBrains Mono 12px/16px) for DOI/citation counts.
- Table headers strictly use `label-md` with uppercase transformations, 0.04em tracking, and `#4A5568` color.
- Strict lining figures (`font-variant-numeric: tabular-nums`) are enforced system-wide across all data tables and numeric counters.

## Layout & Spacing

The layout is built for high-density desktop screens (optimized for 1920×1080 and 1440×900 scientific and administrative workstations).

### Desktop Frame Architecture
- **Persistent Shell:** 
  - Fixed Collapsible Sidebar: `240px` (expanded) / `64px` (collapsed).
  - Main Administrative Canvas: Fluid 12-column grid.
  - Contextual Review Drawer / Dossier Inspector: `440px` right-pinned layout for side-by-side manuscript verification.
- **Grid Structure:**
  - 12-column layout with fixed `16px` (`space-md`) gutters between operational columns.
  - Canvas margins locked at `24px` (`space-lg`) on widescreen layouts; downscaled to `16px` on tablet viewports.
  - Form field groupings and metric cards align horizontally along the 8pt grid (`8px`, `16px`, `24px`, `32px`).

### Adaptation & Reflow
- **Breakpoints:**
  - Desktop Ultra-Wide: `≥ 1600px` (Enables three-column side-by-side views: Navigation, Master Table, Document Preview).
  - Desktop Standard: `1200px – 1599px` (Two-column layout: Navigation, Master Table; Document Preview switches to sliding modal drawer).
  - Tablet Landscape: `992px – 1199px` (Sidebar auto-collapses to `64px` icon dock; tables display horizontal sticky columns).

## Elevation & Depth

This design system avoids heavy shadows and decorative skeuomorphism in favor of structural clarity: **Low-contrast Outlines** coupled with **Subtle Tonal Layers**.

### Elevation Scale
- **Level 0 (Base Substrate):** `#F7FAFC` canvas. Flat, matte, anchor layer.
- **Level 1 (Card & Section Containers):** `#FFFFFF` fill bounded by a crisp `1px` border of `#E2E8F0`. No shadow is applied; borders define all boundary constraints.
- **Level 2 (Active Focus & Interactive Hover):** `#FFFFFF` fill with a dual border effect: `1px solid #CBD5E0` paired with an ambient shadow: `0 2px 4px rgba(26, 54, 93, 0.06)`.
- **Level 3 (Popovers, Dropdowns, Datepickers):** `#FFFFFF` fill, `1px solid #CBD5E0`, shadow: `0 4px 12px rgba(26, 54, 93, 0.12)`.
- **Level 4 (Modal Windows & Dossier Overlays):** `#FFFFFF` fill, `1px solid #A0AEC0`, shadow: `0 12px 28px rgba(26, 54, 93, 0.18)`. Backdrop utilizes `#1A365D` with 45% opacity and a `2px` blur for contextual focus.

## Shapes

The geometric framework is calibrated to **Level 1 (Soft)**:
- **Base Components:** Form controls, primary action buttons, toolbars, and cards use a disciplined radius of `4px` (`0.25rem`). This preserves high screen efficiency and compact data density without the harsh visual fatigue of sharp 90-degree corners.
- **Container Elements (`rounded-lg`):** Dossier cards, preview panels, and modal containers use `8px` (`0.5rem`).
- **Metric Badges & Quartile Pills:** Maintain a semi-condensed rectangular aesthetic (`4px` corner radius) rather than pill shapes, reinforcing institutional cataloging traditions.

## Components

### Buttons
- **Primary Institutional Action:** Background `#1A365D`, text `#FFFFFF`, radius `4px`, padding `8px 16px`. Hover: `#152C4C`. Active: `#0F1F38`. Focus: `2px` ring `#DD6B20` with `2px` offset.
- **Secondary Academic (Approval / Red Action):** Background `#C53030`, text `#FFFFFF`. Hover: `#9B2C2C`. Focus: `2px` ring `#C53030`.
- **Subtle / Secondary Action:** Background `#FFFFFF`, border `1px solid #E2E8F0`, text `#1A365D`. Hover: Background `#EDF2F7`, border `#CBD5E0`.
- **Icon Utility Actions:** Sized to `32px × 32px` square, `4px` radius, transparent fill, hover background `#EDF2F7`, stroke `#4A5568`.

### Quartile & Index Badges
- Displayed with strict monospace alignment (`JetBrains Mono`, `11px`, bold):
  - **Q1:** Border `1px solid #821A1A`, text `#821A1A`, background `#FFF5F5`, icon glyph `⯁`.
  - **Q2:** Border `1px solid #1E4E8C`, text `#1E4E8C`, background `#EBF8FF`, icon glyph `★`.
  - **Q3:** Border `1px solid #1C6944`, text `#1C6944`, background `#F0FFF4`, icon glyph `●`.
  - **Q4:** Border `1px solid #3D4852`, text `#3D4852`, background `#EDF2F7`, icon glyph `■`.

### Input Fields & Selects
- Height: Standardized at `36px` for dense data entry forms (`28px` for inline table editing).
- Background `#FFFFFF`, border `1px solid #E2E8F0`, text `#2D3748`, radius `4px`, padding `0 12px`.
- Active focus state: Border color `#1A365D`, box-shadow `0 0 0 1px #1A365D`.
- Error state: Border color `#C53030`, background `#FFF5F5`.

### Checkboxes & Radio Buttons
- Checkbox: `16px × 16px`, `3px` radius, `1.5px solid #A0AEC0`. Checked: Background `#1A365D`, border `#1A365D`, checkmark `#FFFFFF`.
- Radio: `16px × 16px` circular, `1.5px solid #A0AEC0`. Selected: Border `#1A365D`, inner dot `6px` solid `#1A365D`.

### Academic Data Tables & Lists
- Row height: Fixed at `44px` for data density; alternating row shading: `#FFFFFF` and `#F7FAFC`.
- Divider borders: `1px solid #E2E8F0`.
- Row hover: Background `#EDF2F7` with left accent line: `3px solid #1A365D`.
- Sorting and column header rows: Background `#EDF2F7`, height `36px`, sticky positioning.

### Dossier & Scientific Cards
- Padding: `16px` (`space-md`).
- Background: `#FFFFFF`, border: `1px solid #E2E8F0`, radius: `8px`.
- Card Header: Border-bottom `1px solid #EDF2F7`, padding-bottom `12px`, marginBottom `12px`. Displays institutional section titles with supporting metadata tags aligned to the right edge.