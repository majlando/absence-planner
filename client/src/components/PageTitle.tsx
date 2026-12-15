// The text in the browser tab, e.g. "My requests | Absence Planner".
// React moves a <title> from anywhere in the page into the <head> by itself.
// It must get one piece of text, so the text is built with `...` first.
export function PageTitle({ text }: { text: string }) {
  return <title>{`${text} | Absence Planner`}</title>
}
