"""Inicia las pruebas completas con una base temporal."""
from pathlib import Path
import runpy
runpy.run_path(str(Path(__file__).with_name('verificar_todo.py')), run_name='__main__')
