# UI design guidance

## Direction

Grades uses a calm, light productivity interface for teachers. Use system fonts, clear hierarchy, neutral canvas and surfaces, and a restrained blue accent. Keep surfaces flat or subtly separated by borders; avoid gradients, large shadows, oversized cards, and decorative motion. Preserve familiar, accessible controls and visible keyboard focus.

## CSS conventions

- Global tokens and shared element/Bootstrap styles live in `Grades.Client/wwwroot/css/app.css`. The stylesheet loads after Bootstrap, so it can provide the app defaults without editing the vendored Bootstrap file.
- Define color, spacing, radius, and width values as `:root` custom properties. Prefer these tokens over repeated literal values.
- Use standard HTML and existing Bootstrap/BlazorStrap classes (`.btn-primary`, `.btn-secondary`, `.btn-danger`, `.form-control`, `.card`) for common controls. Add a small semantic class only when those hooks do not express the need. Do not create a custom component framework.
- Keep component-specific layout rules in the matching `.razor.css` file. Avoid duplicating global control styles there.
- Interaction states must include hover, disabled, validation, and a clear `:focus-visible` treatment. Do not remove browser focus indication.

## Layout principles

- Keep the reading and form flow compact. The shared content region uses a 76rem maximum width; prose-oriented views should stay near 48rem.
- Use the spacing scale (`--space-1` through `--space-7`) to give headings, fields, groups, and sections consistent rhythm.
- Use small, consistent radii and one-pixel borders to group related content. Reserve filled surfaces for meaningful grouping rather than wrapping every item in a card.
- At widths below about 641px, allow content to use the available width with comfortable side padding; avoid fixed-width controls and columns that force horizontal scrolling.
- Keep typography responsive and readable. Use heading levels for document structure, not merely visual size.
- Give each routed page a Finnish page title and a single descriptive `h1`. Use page-scoped CSS for layout that belongs to one page; use shared controls from `app.css`.
- Keep navigation links and empty-state actions pointed at the existing routes, and provide Finnish loading and not-found messages.

This guidance establishes shared visual foundations. Page-specific redesigns should be handled separately and preserve existing behavior.
