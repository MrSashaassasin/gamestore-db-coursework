-- =====================================================================
-- Курсовой проект по дисциплине «Организация баз данных»
-- Тема: Программная система «Интернет-магазин видеоигр»
-- Студент: Малахов Александр Александрович, гр. 424-1, каф. АОИ ТУСУР
-- Сборник SQL-запросов, используемых в информационной системе
-- =====================================================================

-- 1. Авторизация сотрудника с получением его роли (INNER JOIN)
SELECT
    e.id_employee,
    e.last_name,
    e.first_name,
    e.middle_name,
    e.email,
    e.password_hash,
    r.role_name
FROM employees e
INNER JOIN employee_roles r ON r.id_role = e.id_role
WHERE LOWER(e.email) = LOWER(:email);

-- 2. Авторизация клиента по электронной почте
SELECT
    c.id_customer,
    c.full_name,
    c.birth_date,
    c.email,
    c.phone,
    c.password_hash
FROM customers c
WHERE LOWER(c.email) = LOWER(:email);

-- 3. Регистрация нового клиента
INSERT INTO customers (full_name, birth_date, email, phone, password_hash)
VALUES (:full_name, :birth_date, :email, :phone, :password_hash)
RETURNING id_customer;

-- 4. Выборка каталога игр с поиском, многокритериальной фильтрацией и расчётом среднего рейтинга (LEFT JOIN + GROUP BY)
SELECT
    g.id_game,
    g.article,
    g.title,
    gn.name AS genre_name,
    pl.name AS platform_name,
    pb.name AS publisher_name,
    g.price,
    g.age_rating,
    g.stock_quantity,
    COALESCE(ROUND(AVG(rv.rating)::numeric, 2), 0) AS avg_rating,
    COUNT(rv.id_review) AS reviews_count
FROM games g
INNER JOIN genres gn ON gn.id_genre = g.id_genre
INNER JOIN platforms pl ON pl.id_platform = g.id_platform
INNER JOIN publishers pb ON pb.id_publisher = g.id_publisher
LEFT JOIN reviews rv ON rv.id_game = g.id_game
WHERE (:search_query IS NULL OR g.title ILIKE '%' || :search_query || '%' OR g.article ILIKE '%' || :search_query || '%')
  AND (:id_genre IS NULL OR g.id_genre = :id_genre)
  AND (:id_platform IS NULL OR g.id_platform = :id_platform)
  AND (:id_publisher IS NULL OR g.id_publisher = :id_publisher)
  AND (:min_price IS NULL OR g.price >= :min_price)
  AND (:max_price IS NULL OR g.price <= :max_price)
  AND (:only_in_stock = FALSE OR g.stock_quantity > 0)
GROUP BY g.id_game, gn.name, pl.name, pb.name
ORDER BY g.title ASC;

-- 5. Транзакционное оформление заказа клиентом со списанием остатков на складе
BEGIN;

INSERT INTO orders (order_number, order_date, total_amount, id_customer, id_employee, id_order_status, id_payment_method)
VALUES (:order_number, CURRENT_TIMESTAMP, :total_amount, :id_customer, NULL, 1, :id_payment_method)
RETURNING id_order;

INSERT INTO order_positions (quantity, price, id_game, id_order)
VALUES (:quantity, :price, :id_game, :id_order);

UPDATE games
SET stock_quantity = stock_quantity - :quantity
WHERE id_game = :id_game AND stock_quantity >= :quantity;

COMMIT;

-- 6. История заказов клиента с детализацией статуса и способа оплаты
SELECT
    o.id_order,
    o.order_number,
    o.order_date,
    o.total_amount,
    os.status_name,
    pm.method_name,
    COALESCE(e.last_name || ' ' || e.first_name, 'Не назначен') AS manager_name
FROM orders o
INNER JOIN order_statuses os ON os.id_order_status = o.id_order_status
INNER JOIN payment_methods pm ON pm.id_payment_method = o.id_payment_method
LEFT JOIN employees e ON e.id_employee = o.id_employee
WHERE o.id_customer = :id_customer
ORDER BY o.order_date DESC;

-- 7. Проверка факта покупки игры клиентом перед публикацией отзыва
SELECT EXISTS (
    SELECT 1
    FROM orders o
    INNER JOIN order_positions op ON op.id_order = o.id_order
    INNER JOIN order_statuses os ON os.id_order_status = o.id_order_status
    WHERE o.id_customer = :id_customer
      AND op.id_game = :id_game
      AND os.status_name <> 'Отменен'
) AS has_purchased;

-- 8. Смена статуса заказа менеджером и закрепление ответственного сотрудника
UPDATE orders
SET id_order_status = :new_status_id,
    id_employee = :id_employee
WHERE id_order = :id_order;

-- 9. Контроль складских остатков (товары с критическим остатком <= 5 шт.)
SELECT
    g.id_game,
    g.article,
    g.title,
    pl.name AS platform_name,
    g.stock_quantity,
    g.price
FROM games g
INNER JOIN platforms pl ON pl.id_platform = g.id_platform
WHERE g.stock_quantity <= 5
ORDER BY g.stock_quantity ASC, g.title ASC;

-- 10. Аналитический отчёт администратора: Выручка и продажи за заданный период
SELECT
    DATE(o.order_date) AS sale_day,
    COUNT(DISTINCT o.id_order) AS orders_count,
    SUM(op.quantity) AS copies_sold,
    SUM(op.quantity * op.price) AS daily_revenue
FROM orders o
INNER JOIN order_positions op ON op.id_order = o.id_order
INNER JOIN order_statuses os ON os.id_order_status = o.id_order_status
WHERE o.order_date BETWEEN :date_from AND :date_to
  AND os.status_name <> 'Отменен'
GROUP BY DATE(o.order_date)
ORDER BY sale_day ASC;

-- 11. Аналитический отчёт администратора: Топ продаваемых видеоигр (по популярности и выручке)
SELECT
    g.article,
    g.title,
    gn.name AS genre_name,
    pl.name AS platform_name,
    SUM(op.quantity) AS total_copies_sold,
    SUM(op.quantity * op.price) AS total_revenue,
    COALESCE(ROUND(AVG(rv.rating)::numeric, 2), 0) AS avg_rating
FROM order_positions op
INNER JOIN orders o ON o.id_order = op.id_order
INNER JOIN order_statuses os ON os.id_order_status = o.id_order_status
INNER JOIN games g ON g.id_game = op.id_game
INNER JOIN genres gn ON gn.id_genre = g.id_genre
INNER JOIN platforms pl ON pl.id_platform = g.id_platform
LEFT JOIN reviews rv ON rv.id_game = g.id_game
WHERE os.status_name <> 'Отменен'
  AND o.order_date BETWEEN :date_from AND :date_to
GROUP BY g.id_game, g.article, g.title, gn.name, pl.name
ORDER BY total_copies_sold DESC, total_revenue DESC;

-- 12. Статистика продаж в разрезе жанров и игровых платформ
SELECT
    gn.name AS genre_name,
    pl.name AS platform_name,
    COUNT(DISTINCT o.id_order) AS orders_count,
    SUM(op.quantity) AS sold_units,
    SUM(op.quantity * op.price) AS revenue
FROM order_positions op
INNER JOIN orders o ON o.id_order = op.id_order
INNER JOIN order_statuses os ON os.id_order_status = o.id_order_status
INNER JOIN games g ON g.id_game = op.id_game
INNER JOIN genres gn ON gn.id_genre = g.id_genre
INNER JOIN platforms pl ON pl.id_platform = g.id_platform
WHERE os.status_name <> 'Отменен'
GROUP BY gn.name, pl.name
ORDER BY revenue DESC;
