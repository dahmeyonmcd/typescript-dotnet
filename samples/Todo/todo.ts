// Todo helpers — pure functions over primitive and array types, ideal for the JSON boundary.

export function createTodo(id: number, title: string): string {
    return JSON.stringify({ id, title, done: false });
}

export function completeCount(done: boolean[]): number {
    let count: number = 0;
    for (const d of done) {
        if (d) {
            count = count + 1;
        }
    }
    return count;
}

export function normalizeTitles(titles: string[]): string[] {
    return titles.map(t => t.trim()).filter(t => t.length > 0);
}

export function isDone(todoJson: string): boolean {
    const todo = JSON.parse(todoJson);
    return todo.done === true;
}
