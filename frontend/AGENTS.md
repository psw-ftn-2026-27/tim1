# Frontend

Mandatory patterns for `frontend/`. The root `AGENTS.md` holds the project context and
the rules that apply to both tiers; this file adds the frontend-specific ones. If a
pattern you are about to write is not described here, stop and ask.

The guiding constraint: students are frontend novices who know HTML, CSS, JavaScript
and the basics of React, and nothing about Angular. Favour code they can read over code
that is clever. Do not mirror the backend layering — there are no invariants to protect
and no persistence to abstract. The architecture is three rules inside a module
(use-case groups, pages and presentational components, queries in the page and commands
in the group's service) plus one rule between modules: they never import from each
other. Nothing more.

## Shape

Single `ng new` workspace on the current Angular major (v22 at the time of writing).
One application. No Nx, no libraries, no `NgModule`, no component library. Standalone
components only, zoneless, `OnPush` by default (both are the `ng new` defaults; do not
opt out of either).

```
frontend/src/
  styles.scss                @use of the four partials below, nothing else   [platform]
  styles/
    _tokens.scss             colours, spacing, radius, type as CSS custom properties
    _base.scss               reset, body, headings, links
    _layout.scss             page container, stack, grid helpers
    _components.scss         global classes: button, card, form field, table
  app/
    core/                    auth (state, interceptor, login, register, confirm-email,
                             email-confirmation-banner, forgot-password,
                             reset-password, accept-invitation), consent (state, banner),
                             analytics (service, event catalog, README), search (header search,
                             types, README), notifications (hub connection, toasts, README),
                             home,
                             app.routes.ts                                    [platform]
    shared/
      util/
      api/                   shared types (PageResult, ProblemDetails),
                             mirror the server, no client-only fields          [platform]
      ui/                    shared components any module may use: image-upload,
                             avatar-upload, protected-image, map, user-avatar,
                             user-link, postcard-preview, notification-type-icon
                             (also used by the core/notifications toasts); additions
                             need a decision                                    [platform]
    modules/
      <name>/
        api/                 this module's DTO types, mirror the server, no client-only fields
        tour-browsing/       one folder per use-case group, named as on the backend
          tour-list/         a page: named in the routes file, declares its resource
            tour-list.ts
            tour-list.html
            tour-list.scss
          tour-card/         a presentational component, used by the pages next to it
        tour-authoring/
          create-tour/
          my-tours/
          tour-authoring.ts  the group's service: its commands, nothing else
        <name>.routes.ts     the module's routes, lazy-loaded by core/app.routes.ts; the
                             only module file imported from outside the module
```

A module is a flat list of use-case groups. A group is a flat list of component
folders plus at most one service file. That is the whole layout, and it follows the
2025 Angular style guide: organise by feature, never by type, so there are no
`pages/`, `components/` or `services/` folders. Three rules place any file:

1. A group is the set of screens serving one user goal. Reuse the backend's
   application-layer group names (`blog-reading`, `blog-authoring`). A component that
   only appears inside another group's screen lives with that screen; the frontend has
   fewer groups than the backend because it groups screens, not operations. A page's
   commands go into its own group's service even when the backend serves them from a
   different group.
2. Every component gets its own folder inside its group, exactly what
   `ng generate component` produces: `tour-list.ts`, `tour-list.html`,
   `tour-list.scss`, no `.component` suffix. Generate with `ng g c tour-browsing/tour-list`
   from the module folder. A client-only type is exported from the file of the
   component whose input or output uses it; other components import it from there.
3. Queries live in the page as an `httpResource`; commands live in the group's
   service. A page that runs a command reloads its own resource afterwards.

The smart/dumb split is visible in the code rather than in folder names: the routes
file lists every page, a page may inject services, a presentational component injects
nothing.

## Rules

- A module may import from its own folder, from `shared/`, from `core/auth` (the
  current user) and from `core/analytics` (the `Analytics` service and the event catalog).
  Nothing else, and never anything from another module. The one exception is the
  platform-owned `notifications` module, which may also import the `Notifications` service
  from `core/notifications` (see the Angular subset below).
- Enforced by `no-restricted-imports` in `eslint.config.js` (`angular-eslint`, flat
  config), one block per module whose regex names the sibling modules. It runs locally with `npm run lint` and in CI on every push to
  `main` or `development` and every pull request. This is a lint rule, not a compiler guarantee. Unlike
  the backend, nothing structurally prevents a violation.
- Routes are lazy-loaded per module with `loadChildren` from `core/app.routes.ts`. That
  file is platform-owned and set up once.
- A module uses another module in exactly two ways. To show the other module's screen,
  navigate to its route with `routerLink`; a URL is plain text, so nothing is imported.
  To show the other module's data, the module's own backend composes it through
  `Contracts` and returns it in the module's own DTO, so the page reads only its own
  module's endpoints, and the page's DTO is mirrored in the module's own `api/`. There
  is no third way: a module never uses another module's component or type, never calls
  another module's endpoints, and never shares state with it.
- A module's route paths are its only surface toward other modules. Renaming or
  removing a path another module links to is a cross-team change; flag it.
- The one legitimately shared state modules read is the current user (identity, roles) in
  `core/`; only the platform team writes it. The visitor's analytics consent lives in
  `core/consent` and is read only by the shell and the analytics service in `core/`; modules
  never import from `core/consent`.

## The Angular subset

Students learn exactly this subset and the code uses nothing outside it. Adding a
construct means adding a lesson, so treat it as a platform decision.

- Components: standalone, `inject()` for dependencies (never constructor injection),
  `input()` / `output()` signals (never decorators), `host` property (never
  `@HostBinding`), `protected` members read by the template, `readonly` on
  framework-initialised properties.
- Templates: built-in control flow (`@if`, `@for`, `@switch`), `class` and `style`
  bindings. No `*ngIf`, `*ngFor`, `NgClass`, `NgStyle`. No template reference
  variables (`#name`); every value the user types goes through Signal Forms.
- State: `signal()` and `computed()`. `effect()` only when a signal must
  drive something outside the component tree, and it needs a reason. Page-scoped state, including its read resources, lives in the page.
  State that outlives a page lives in a service holding signals, `providedIn: 'root'`.
- HTTP: `httpResource()` in the page for reads (it carries loading and error state as
  signals, and a fresh one is created on every visit); `HttpClient` with
  `firstValueFrom` in the group's service for writes. Functional interceptors
  (`HttpInterceptorFn`, `withInterceptors`) in `core/`.
- Forms: Signal Forms (`form()`, `FormField`, validators from
  `@angular/forms/signals`). No Reactive Forms, no template-driven forms. A search field
  whose value drives an `httpResource` address may delay the update with
  `debounce(path, 300)` from the same package, so the server is not asked on every key.
- Routing: `router-outlet`, `routerLink`, `routerLinkActive` (marks the current section
  in the navigation), `loadChildren`, route parameters bound as
  signal inputs via `withComponentInputBinding`; `inject(Router)` only for navigation
  after a command.
- Platform decision, only for `shared/ui/`: `URL.createObjectURL` / `revokeObjectURL`
  (local preview, protected image), `ngOnDestroy` (to revoke what the component created)
  and one `effect()` in `protected-image` and in `user-avatar`. Feature modules use the components, not the
  constructs.
- In `shared/ui/map/`, `ElementRef` and `afterNextRender` hand the rendered map container to
  Leaflet, `DestroyRef` releases the map, and an `effect()` keeps Leaflet markers in sync
  with the pin input. A second effect synchronizes routing with the optional route input.
  The map may inject its adjacent routing service, which uses browser `fetch` and
  `AbortController` for direct public routing requests without application credentials.
  The adjacent address lookup asks Nominatim for the address of a selected location the same
  way; never use `HttpClient` for an outside service, because the interceptor adds the user's
  token. Consumers use the Angular component's inputs and outputs.
- Platform decision, only for the `scrapbook-book` component of the Social module: pointer events
  with `setPointerCapture`, `getBoundingClientRect` of the element an event happened on,
  `requestAnimationFrame` / `cancelAnimationFrame` for the swaying of a carried item, `matchMedia`
  to respect switched-off animations, and `ngOnDestroy` to stop the animation. Everything else in
  it is a CSS transition or animation; no animation or drag library.
- Platform decision, only for `core/analytics/`: one `effect()` in the analytics service sends
  `page_view` when the consent choice or `Router.lastSuccessfulNavigation` (a signal) changes,
  and a second one sets the user role in GA when the signed-in user or the consent choice
  changes. The analytics service injects `Router` to read `lastSuccessfulNavigation` and to
  call `serializeUrl`, because the rule otherwise allows `Router` only for navigation.
  Also only for `core/analytics/`: `track` is generic over `keyof EventParams`, so the compiler
  ties each event name to its parameters; modules call it and never write such types.
- Platform decision, only for `core/notifications/`: the service holds a `@microsoft/signalr`
  connection to `/hubs/notifications`, and one `effect()` on the `Auth` user opens it on sign-in
  and stops it on sign-out, because the connection lives outside the component tree. Hub events
  arrive through `connection.on` callbacks, not RxJS. Because `core/` never imports from a
  module, the shell keeps its own small mirror of the hub message types in `hub-messages.ts`.
- Platform decision, only for the `notification-list` page of the `notifications` module: it
  reads `received` from the `core/notifications` service, and one `effect()` reloads its
  resource when a notification arrives live, so the open list shows it without a refresh.
  Feature modules do neither.
- Platform decision, only for `core/search/`: the header search injects `Router` for two
  things: `navigate` opens the highlighted hit on Enter, and `lastSuccessfulNavigation`
  (a signal) with `serializeUrl` tells which part of the app the user is in, so that its
  result group goes first. Mouse clicks still use `routerLink`.
- No RxJS in student code. `Observable` appears only as the return type of `HttpClient`
  writes, immediately awaited. No NgRx, no facades.

## Styling

No component library. Styling is plain SCSS, deliberately minimal: elegant defaults in
lean files that students extend, not a design system. The four global partials in
`src/styles/` are platform-owned and short. Theming means editing `_tokens.scss` and
nothing else; every colour, spacing and font value elsewhere refers to a custom property
defined there.

Where a style goes, in order:

1. A token value changes: `_tokens.scss`.
2. A class used by more than one module: `_components.scss` or `_layout.scss`. Adding a
   global class is shared code and follows the same promotion rule as `shared/`.
3. Everything else: the component's own `.scss`, under default (emulated) encapsulation.
   Never `::ng-deep`.

Do not hand-roll a design system, do not add utility-class frameworks, do not add styling
wrappers to `shared/ui/` unprompted. Visual consistency across modules is an open problem
assigned to the platform team, and misalignment is an accepted learning experience.

## Conventions

- In feature modules, DTO types mirror the backend's Application DTOs one to one: one
  file per module in `modules/<name>/api/`, shared envelope types in `shared/api/`, so
  the import boundary covers types as well. Client-only types follow rule 2 above.
  There is no `models/` folder; a client-only type with no single owning component is
  a case to raise, not a reason to invent one. There is no generator. The change that alters a DTO on the
  backend also updates the mirrored type in the same commit, and nothing else ever
  touches these files: no client-only fields, no renames, no extra types. Mapping
  rules: enum to a union of string literals, `Guid` and `DateTime` to `string`,
  nullable to `| null`, nested DTO to a nested interface, collection to an array.
  A field the client does not use is still mirrored.
- A page component owns the interaction: it declares its read resource, injects its
  group's service for commands, and passes plain values down to presentational
  components, which take `input()`s and raise `output()`s and inject nothing.
- A presentational component may take a function input that runs a command of the page's
  group service: `[upload]="uploadImage"`, with `uploadImage = (file: File) =>
  this.blogAuthoring.uploadImage(file)` in the page. The command stays in the module; the
  component only calls it.
- Exceptions to "inject nothing" in `shared/ui/` include the DOM access, cleanup and
  routing service scoped to the Leaflet map above. A shared component that reads
  protected content (`protected-image`) fetches it itself with `httpResource`, because a
  plain `<img src>` sends no token. The page passes only the address; the server decides
  who may see it. These exceptions apply only to the named shared components.
- `user-avatar` shows a user anywhere from the user ID alone. It fetches the picture itself
  from Social (`/api/social/profiles/{userId}/picture`), the one exception to "never calls
  another module's endpoints", so modules never carry pictures in their DTOs. It injects
  `UserPictures`, a service next to it whose signal makes the avatars on the screen read the
  picture again; the page that saves a profile calls `changed()` after its command. The colours
  of the generated icon are computed from the user ID, so they are not tokens.
- `user-link` shows a user as `user-avatar` and the username, together one link to the profile. Use it
  wherever a user's name is shown; where a click on the row picks the person, use only
  `user-avatar`. An empty name means the account no longer exists: "Unknown user", no link.
- `postcard-preview` draws a postcard from its design. The page passes the address of the photo on
  its own module's endpoint (or null, for the neutral picture), because the owner and a visitor
  read it from different addresses. Its sizes follow its own width, so it can also be shown small.
- `avatar-upload` lets a user choose or remove their own picture and shows it at once. It takes
  the page's upload command as a function input, like `image-upload`, and reports the picture ID
  (null after removal); the page sends that ID when it saves.
- Do not produce Vitest tests unless specifically instructed. Frontend testing is not
  taught; it is a platform-team assignment.
