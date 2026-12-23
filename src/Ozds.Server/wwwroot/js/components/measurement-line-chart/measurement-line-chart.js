export function attachCursorLine(host, line) {
  if (!host || !line) {
    return;
  }
  const hide = () => {
    line.style.display = "none";
  };
  host.addEventListener("mousemove", (event) => {
    const grid = host.querySelector(".apexcharts-grid");
    if (host.dataset.cursorLine !== "on" || !grid) {
      hide();
      return;
    }
    const plot = grid.getBoundingClientRect();
    const box = host.getBoundingClientRect();
    if (
      event.clientX < plot.left ||
      event.clientX > plot.right ||
      event.clientY < plot.top ||
      event.clientY > plot.bottom
    ) {
      hide();
      return;
    }
    line.style.top = `${plot.top - box.top}px`;
    line.style.height = `${plot.height}px`;
    line.style.transform = `translateX(${event.clientX - box.left}px)`;
    line.style.display = "block";
  });
  host.addEventListener("mouseleave", hide);
}
