from flask import Flask, jsonify, request
from flask_cors import CORS
import json
import os
from datetime import datetime

app = Flask(__name__)
CORS(app)

DATA_FILE = os.path.join(os.path.dirname(__file__), "house_data.json")


def load_data():
    if os.path.exists(DATA_FILE):
        try:
            with open(DATA_FILE, "r", encoding="utf-8") as f:
                return json.load(f)
        except (json.JSONDecodeError, OSError):
            # If file is corrupted or unreadable, back it up and return empty structure
            try:
                backup_path = DATA_FILE + ".bak"
                os.replace(DATA_FILE, backup_path)
            except Exception:
                pass
    return {"tasks": [], "expenses": [], "inventory": [], "notes": []}


def save_data(data):
    # write atomically where possible
    temp_path = DATA_FILE + ".tmp"
    with open(temp_path, "w", encoding="utf-8") as f:
        json.dump(data, f, indent=2)
    try:
        os.replace(temp_path, DATA_FILE)
    except Exception:
        # fallback
        os.remove(temp_path)
        with open(DATA_FILE, "w", encoding="utf-8") as f:
            json.dump(data, f, indent=2)


def ensure_json_body():
    if not request.is_json:
        return None, (jsonify({"error": "Request body must be application/json"}), 400)
    body = request.get_json(silent=True)
    if not isinstance(body, dict):
        return None, (jsonify({"error": "Invalid JSON body"}), 400)
    return body, None


# Tasks endpoints
@app.route("/api/tasks", methods=["GET"])
def get_tasks():
    data = load_data()
    return jsonify(data.get("tasks", []))


@app.route("/api/tasks", methods=["POST"])
def add_task():
    body, err = ensure_json_body()
    if err:
        return err
    data = load_data()
    task = body
    task.setdefault("date", datetime.now().strftime("%Y-%m-%d %H:%M"))
    task.setdefault("status", "Pending")
    data.setdefault("tasks", []).append(task)
    save_data(data)
    return jsonify(task), 201


@app.route("/api/tasks/<int:index>", methods=["PUT"])
def update_task(index):
    body, err = ensure_json_body()
    if err:
        return err
    data = load_data()
    tasks = data.get("tasks", [])
    if 0 <= index < len(tasks):
        tasks[index].update(body)
        save_data(data)
        return jsonify(tasks[index])
    return jsonify({"error": "Task not found"}), 404


@app.route("/api/tasks/<int:index>", methods=["DELETE"])
def delete_task(index):
    data = load_data()
    tasks = data.get("tasks", [])
    if 0 <= index < len(tasks):
        deleted = tasks.pop(index)
        save_data(data)
        return jsonify(deleted)
    return jsonify({"error": "Task not found"}), 404


# Expenses endpoints
@app.route("/api/expenses", methods=["GET"])
def get_expenses():
    data = load_data()
    return jsonify(data.get("expenses", []))


@app.route("/api/expenses", methods=["POST"])
def add_expense():
    body, err = ensure_json_body()
    if err:
        return err
    data = load_data()
    expense = body
    expense.setdefault("date", datetime.now().strftime("%Y-%m-%d"))
    # Normalize amount to a number if possible
    amt = expense.get("amount")
    try:
        if isinstance(amt, str):
            expense["amount"] = float(amt)
        elif isinstance(amt, (int, float)):
            expense["amount"] = float(amt)
        else:
            expense["amount"] = 0.0
    except Exception:
        expense["amount"] = 0.0
    data.setdefault("expenses", []).append(expense)
    save_data(data)
    return jsonify(expense), 201


@app.route("/api/expenses/<int:index>", methods=["DELETE"])
def delete_expense(index):
    data = load_data()
    expenses = data.get("expenses", [])
    if 0 <= index < len(expenses):
        deleted = expenses.pop(index)
        save_data(data)
        return jsonify(deleted)
    return jsonify({"error": "Expense not found"}), 404


@app.route("/api/expenses/total", methods=["GET"])
def get_expense_total():
    data = load_data()
    total = 0.0
    for e in data.get("expenses", []):
        try:
            amt = e.get("amount", 0)
            total += float(amt)
        except Exception:
            continue
    return jsonify({"total": total})


# Inventory endpoints
@app.route("/api/inventory", methods=["GET"])
def get_inventory():
    data = load_data()
    return jsonify(data.get("inventory", []))


@app.route("/api/inventory", methods=["POST"])
def add_inventory():
    body, err = ensure_json_body()
    if err:
        return err
    data = load_data()
    item = body
    item.setdefault("date", datetime.now().strftime("%Y-%m-%d"))
    # Normalize quantity to string to keep compatibility with front-end
    qty = item.get("quantity")
    if qty is None:
        item["quantity"] = ""
    else:
        item["quantity"] = str(qty)
    data.setdefault("inventory", []).append(item)
    save_data(data)
    return jsonify(item), 201


@app.route("/api/inventory/<int:index>", methods=["DELETE"])
def delete_inventory(index):
    data = load_data()
    inventory = data.get("inventory", [])
    if 0 <= index < len(inventory):
        deleted = inventory.pop(index)
        save_data(data)
        return jsonify(deleted)
    return jsonify({"error": "Item not found"}), 404


# Notes endpoints
@app.route("/api/notes", methods=["GET"])
def get_notes():
    data = load_data()
    return jsonify(data.get("notes", []))


@app.route("/api/notes", methods=["POST"])
def add_note():
    body, err = ensure_json_body()
    if err:
        return err
    data = load_data()
    note = body
    note.setdefault("date", datetime.now().strftime("%Y-%m-%d %H:%M"))
    data.setdefault("notes", []).append(note)
    save_data(data)
    return jsonify(note), 201


@app.route("/api/notes/<int:index>", methods=["DELETE"])
def delete_note(index):
    data = load_data()
    notes = data.get("notes", [])
    if 0 <= index < len(notes):
        deleted = notes.pop(index)
        save_data(data)
        return jsonify(deleted)
    return jsonify({"error": "Note not found"}), 404


if __name__ == "__main__":
    print("Starting Python Backend on http://localhost:5000")
    app.run(debug=True, port=5000)