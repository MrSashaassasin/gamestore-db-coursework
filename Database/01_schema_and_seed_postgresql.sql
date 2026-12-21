-- =====================================================================
-- Курсовой проект по дисциплине «Организация баз данных»
-- Тема: Программная система «Интернет-магазин видеоигр»
-- Обозначение: RU.TUSUR.2442082
-- Студент: Малахов Александр Александрович, гр. 424-1, каф. АОИ ТУСУР
-- Руководитель: доцент каф. АОИ, канд. техн. наук, доцент Сенченко П. В.
-- Скрипт создания схемы базы данных и наполнения демонстрационными данными (СУБД PostgreSQL)
-- =====================================================================

-- Очистка объектов перед созданием (в порядке, обратном зависимостям)
DROP VIEW IF EXISTS vw_catalog_games CASCADE;
DROP VIEW IF EXISTS vw_sales_analytics CASCADE;

DROP TABLE IF EXISTS order_positions CASCADE;
DROP TABLE IF EXISTS orders CASCADE;
DROP TABLE IF EXISTS reviews CASCADE;
DROP TABLE IF EXISTS games CASCADE;
DROP TABLE IF EXISTS reports CASCADE;
DROP TABLE IF EXISTS employees CASCADE;
DROP TABLE IF EXISTS employee_roles CASCADE;
DROP TABLE IF EXISTS customers CASCADE;
DROP TABLE IF EXISTS payment_methods CASCADE;
DROP TABLE IF EXISTS order_statuses CASCADE;
DROP TABLE IF EXISTS publishers CASCADE;
DROP TABLE IF EXISTS countries CASCADE;
DROP TABLE IF EXISTS platforms CASCADE;
DROP TABLE IF EXISTS genres CASCADE;

-- ---------------------------------------------------------------------
-- 1. Справочник: Жанры видеоигр (genres)
-- ---------------------------------------------------------------------
CREATE TABLE genres (
    id_genre SERIAL PRIMARY KEY,
    name VARCHAR(100) NOT NULL UNIQUE,
    description TEXT
);

COMMENT ON TABLE genres IS 'Справочник жанров видеоигр';
COMMENT ON COLUMN genres.id_genre IS 'Первичный ключ жанра';
COMMENT ON COLUMN genres.name IS 'Наименование жанра (RPG, Action, Strategy и т.д.)';
COMMENT ON COLUMN genres.description IS 'Подробное описание жанра';

-- ---------------------------------------------------------------------
-- 2. Справочник: Платформы (platforms)
-- ---------------------------------------------------------------------
CREATE TABLE platforms (
    id_platform SERIAL PRIMARY KEY,
    name VARCHAR(100) NOT NULL UNIQUE,
    description TEXT
);

COMMENT ON TABLE platforms IS 'Справочник игровых платформ';
COMMENT ON COLUMN platforms.id_platform IS 'Первичный ключ платформы';
COMMENT ON COLUMN platforms.name IS 'Наименование платформы (PC, PlayStation 5, Xbox Series X/S, Nintendo Switch)';
COMMENT ON COLUMN platforms.description IS 'Описание платформы';

-- ---------------------------------------------------------------------
-- 3. Справочник: Страны (countries)
-- ---------------------------------------------------------------------
CREATE TABLE countries (
    id_country SERIAL PRIMARY KEY,
    name VARCHAR(100) NOT NULL UNIQUE
);

COMMENT ON TABLE countries IS 'Справочник стран происхождения издателей';
COMMENT ON COLUMN countries.id_country IS 'Первичный ключ страны';
COMMENT ON COLUMN countries.name IS 'Наименование страны';

-- ---------------------------------------------------------------------
-- 4. Издатели видеоигр (publishers)
-- ---------------------------------------------------------------------
CREATE TABLE publishers (
    id_publisher SERIAL PRIMARY KEY,
    name VARCHAR(150) NOT NULL,
    contact_person VARCHAR(150),
    id_country INTEGER NOT NULL,
    CONSTRAINT fk_publishers_country FOREIGN KEY (id_country)
        REFERENCES countries (id_country)
        ON UPDATE CASCADE
        ON DELETE RESTRICT
);

COMMENT ON TABLE publishers IS 'Издатели и компании-разработчики видеоигр';
COMMENT ON COLUMN publishers.id_publisher IS 'Первичный ключ издателя';
COMMENT ON COLUMN publishers.name IS 'Наименование издателя/компании';
COMMENT ON COLUMN publishers.contact_person IS 'Контактное лицо / представитель';
COMMENT ON COLUMN publishers.id_country IS 'Внешний ключ: страна регистрации';

-- ---------------------------------------------------------------------
-- 5. Каталог видеоигр (games)
-- ---------------------------------------------------------------------
CREATE TABLE games (
    id_game SERIAL PRIMARY KEY,
    title VARCHAR(200) NOT NULL,
    article VARCHAR(50) NOT NULL UNIQUE,
    price NUMERIC(10, 2) NOT NULL CHECK (price >= 0),
    age_rating VARCHAR(10) NOT NULL,
    stock_quantity INTEGER NOT NULL DEFAULT 0 CHECK (stock_quantity >= 0),
    id_genre INTEGER NOT NULL,
    id_platform INTEGER NOT NULL,
    id_publisher INTEGER NOT NULL,
    CONSTRAINT fk_games_genre FOREIGN KEY (id_genre)
        REFERENCES genres (id_genre)
        ON UPDATE CASCADE
        ON DELETE RESTRICT,
    CONSTRAINT fk_games_platform FOREIGN KEY (id_platform)
        REFERENCES platforms (id_platform)
        ON UPDATE CASCADE
        ON DELETE RESTRICT,
    CONSTRAINT fk_games_publisher FOREIGN KEY (id_publisher)
        REFERENCES publishers (id_publisher)
        ON UPDATE CASCADE
        ON DELETE RESTRICT
);

COMMENT ON TABLE games IS 'Каталог видеоигр';
COMMENT ON COLUMN games.id_game IS 'Первичный ключ игры';
COMMENT ON COLUMN games.title IS 'Название видеоигры';
COMMENT ON COLUMN games.article IS 'Уникальный артикул товара';
COMMENT ON COLUMN games.price IS 'Розничная стоимость игры в рублях';
COMMENT ON COLUMN games.age_rating IS 'Возрастной рейтинг (0+, 6+, 12+, 16+, 18+)';
COMMENT ON COLUMN games.stock_quantity IS 'Количество экземпляров на складе';
COMMENT ON COLUMN games.id_genre IS 'Внешний ключ: жанр';
COMMENT ON COLUMN games.id_platform IS 'Внешний ключ: целевая платформа';
COMMENT ON COLUMN games.id_publisher IS 'Внешний ключ: издатель';

-- ---------------------------------------------------------------------
-- 6. Клиенты интернет-магазина (customers)
-- ---------------------------------------------------------------------
CREATE TABLE customers (
    id_customer SERIAL PRIMARY KEY,
    full_name VARCHAR(150) NOT NULL,
    birth_date DATE NOT NULL,
    email VARCHAR(150) NOT NULL UNIQUE,
    phone VARCHAR(20) NOT NULL,
    password_hash VARCHAR(255) NOT NULL
);

COMMENT ON TABLE customers IS 'Зарегистрированные клиенты (покупатели)';
COMMENT ON COLUMN customers.id_customer IS 'Первичный ключ клиента';
COMMENT ON COLUMN customers.full_name IS 'ФИО клиента';
COMMENT ON COLUMN customers.birth_date IS 'Дата рождения';
COMMENT ON COLUMN customers.email IS 'Адрес электронной почты (логин)';
COMMENT ON COLUMN customers.phone IS 'Контактный номер телефона';
COMMENT ON COLUMN customers.password_hash IS 'Хэш пароля (SHA-256) для авторизации';

-- ---------------------------------------------------------------------
-- 7. Отзывы и оценки клиентов (reviews)
-- ---------------------------------------------------------------------
CREATE TABLE reviews (
    id_review SERIAL PRIMARY KEY,
    rating INTEGER NOT NULL CHECK (rating BETWEEN 1 AND 5),
    review_text TEXT,
    review_date TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_customer INTEGER NOT NULL,
    id_game INTEGER NOT NULL,
    CONSTRAINT fk_reviews_customer FOREIGN KEY (id_customer)
        REFERENCES customers (id_customer)
        ON UPDATE CASCADE
        ON DELETE CASCADE,
    CONSTRAINT fk_reviews_game FOREIGN KEY (id_game)
        REFERENCES games (id_game)
        ON UPDATE CASCADE
        ON DELETE CASCADE
);

COMMENT ON TABLE reviews IS 'Отзывы и оценки покупателей на видеоигры';
COMMENT ON COLUMN reviews.id_review IS 'Первичный ключ отзыва';
COMMENT ON COLUMN reviews.rating IS 'Оценка по шкале от 1 до 5';
COMMENT ON COLUMN reviews.review_text IS 'Текст отзыва о товаре';
COMMENT ON COLUMN reviews.review_date IS 'Дата и время публикации отзыва';
COMMENT ON COLUMN reviews.id_customer IS 'Внешний ключ: автор отзыва (клиент)';
COMMENT ON COLUMN reviews.id_game IS 'Внешний ключ: оцениваемая игра';

-- ---------------------------------------------------------------------
-- 8. Справочник: Роли сотрудников (employee_roles)
-- ---------------------------------------------------------------------
CREATE TABLE employee_roles (
    id_role SERIAL PRIMARY KEY,
    role_name VARCHAR(50) NOT NULL UNIQUE
);

COMMENT ON TABLE employee_roles IS 'Справочник ролей сотрудников магазина';
COMMENT ON COLUMN employee_roles.id_role IS 'Первичный ключ роли';
COMMENT ON COLUMN employee_roles.role_name IS 'Наименование роли (Администратор, Менеджер, Старший менеджер)';

-- ---------------------------------------------------------------------
-- 9. Сотрудники магазина (employees)
-- ---------------------------------------------------------------------
CREATE TABLE employees (
    id_employee SERIAL PRIMARY KEY,
    last_name VARCHAR(100) NOT NULL,
    first_name VARCHAR(100) NOT NULL,
    middle_name VARCHAR(100),
    email VARCHAR(150) NOT NULL UNIQUE,
    password_hash VARCHAR(255) NOT NULL,
    id_role INTEGER NOT NULL,
    CONSTRAINT fk_employees_role FOREIGN KEY (id_role)
        REFERENCES employee_roles (id_role)
        ON UPDATE CASCADE
        ON DELETE RESTRICT
);

COMMENT ON TABLE employees IS 'Учетные записи сотрудников интернет-магазина';
COMMENT ON COLUMN employees.id_employee IS 'Первичный ключ сотрудника';
COMMENT ON COLUMN employees.last_name IS 'Фамилия сотрудника';
COMMENT ON COLUMN employees.first_name IS 'Имя сотрудника';
COMMENT ON COLUMN employees.middle_name IS 'Отчество сотрудника';
COMMENT ON COLUMN employees.email IS 'Служебная электронная почта (логин)';
COMMENT ON COLUMN employees.password_hash IS 'Хэш пароля сотрудника (префикс [BLOCKED]: для заблокированных учетных записей)';
COMMENT ON COLUMN employees.id_role IS 'Внешний ключ: роль в системе';

-- ---------------------------------------------------------------------
-- 10. Справочник: Статусы заказов (order_statuses)
-- ---------------------------------------------------------------------
CREATE TABLE order_statuses (
    id_order_status SERIAL PRIMARY KEY,
    status_name VARCHAR(50) NOT NULL UNIQUE
);

COMMENT ON TABLE order_statuses IS 'Справочник статусов обработки заказов';
COMMENT ON COLUMN order_statuses.id_order_status IS 'Первичный ключ статуса заказа';
COMMENT ON COLUMN order_statuses.status_name IS 'Наименование (Новый, В обработке, Оплачен, Отправлен, Выполнен, Отменен)';

-- ---------------------------------------------------------------------
-- 11. Справочник: Способы оплаты (payment_methods)
-- ---------------------------------------------------------------------
CREATE TABLE payment_methods (
    id_payment_method SERIAL PRIMARY KEY,
    method_name VARCHAR(50) NOT NULL UNIQUE
);

COMMENT ON TABLE payment_methods IS 'Справочник способов оплаты заказов';
COMMENT ON COLUMN payment_methods.id_payment_method IS 'Первичный ключ способа оплаты';
COMMENT ON COLUMN payment_methods.method_name IS 'Наименование (Банковская карта, СБП, Электронный кошелек, При получении)';

-- ---------------------------------------------------------------------
-- 12. Заказы (orders)
-- ---------------------------------------------------------------------
CREATE TABLE orders (
    id_order SERIAL PRIMARY KEY,
    order_number VARCHAR(50) NOT NULL UNIQUE,
    order_date TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    total_amount NUMERIC(10, 2) NOT NULL DEFAULT 0.00 CHECK (total_amount >= 0),
    id_customer INTEGER NOT NULL,
    id_employee INTEGER,
    id_order_status INTEGER NOT NULL,
    id_payment_method INTEGER NOT NULL,
    CONSTRAINT fk_orders_customer FOREIGN KEY (id_customer)
        REFERENCES customers (id_customer)
        ON UPDATE CASCADE
        ON DELETE RESTRICT,
    CONSTRAINT fk_orders_employee FOREIGN KEY (id_employee)
        REFERENCES employees (id_employee)
        ON UPDATE CASCADE
        ON DELETE SET NULL,
    CONSTRAINT fk_orders_status FOREIGN KEY (id_order_status)
        REFERENCES order_statuses (id_order_status)
        ON UPDATE CASCADE
        ON DELETE RESTRICT,
    CONSTRAINT fk_orders_payment_method FOREIGN KEY (id_payment_method)
        REFERENCES payment_methods (id_payment_method)
        ON UPDATE CASCADE
        ON DELETE RESTRICT
);

COMMENT ON TABLE orders IS 'Заказы интернет-магазина';
COMMENT ON COLUMN orders.id_order IS 'Первичный ключ заказа';
COMMENT ON COLUMN orders.order_number IS 'Уникальный номер заказа';
COMMENT ON COLUMN orders.order_date IS 'Дата и время оформления заказа';
COMMENT ON COLUMN orders.total_amount IS 'Итоговая стоимость заказа';
COMMENT ON COLUMN orders.id_customer IS 'Внешний ключ: оформивший клиент';
COMMENT ON COLUMN orders.id_employee IS 'Внешний ключ: ответственный менеджер';
COMMENT ON COLUMN orders.id_order_status IS 'Внешний ключ: статус заказа';
COMMENT ON COLUMN orders.id_payment_method IS 'Внешний ключ: способ оплаты';

-- ---------------------------------------------------------------------
-- 13. Позиции заказов (order_positions)
-- ---------------------------------------------------------------------
CREATE TABLE order_positions (
    id_order_position SERIAL PRIMARY KEY,
    quantity INTEGER NOT NULL CHECK (quantity > 0),
    price NUMERIC(10, 2) NOT NULL CHECK (price >= 0),
    id_game INTEGER NOT NULL,
    id_order INTEGER NOT NULL,
    CONSTRAINT fk_order_positions_game FOREIGN KEY (id_game)
        REFERENCES games (id_game)
        ON UPDATE CASCADE
        ON DELETE RESTRICT,
    CONSTRAINT fk_order_positions_order FOREIGN KEY (id_order)
        REFERENCES orders (id_order)
        ON UPDATE CASCADE
        ON DELETE CASCADE
);

COMMENT ON TABLE order_positions IS 'Позиции (состав) заказов интернет-магазина';
COMMENT ON COLUMN order_positions.id_order_position IS 'Первичный ключ позиции заказа';
COMMENT ON COLUMN order_positions.quantity IS 'Количество единиц товара';
COMMENT ON COLUMN order_positions.price IS 'Цена товара на момент оформления заказа';
COMMENT ON COLUMN order_positions.id_game IS 'Внешний ключ: приобретаемая игра';
COMMENT ON COLUMN order_positions.id_order IS 'Внешний ключ: связанный заказ';

-- ---------------------------------------------------------------------
-- 14. Отчеты системы (reports)
-- ---------------------------------------------------------------------
CREATE TABLE reports (
    id_report SERIAL PRIMARY KEY,
    report_type VARCHAR(100) NOT NULL,
    creation_date TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_employee INTEGER NOT NULL,
    CONSTRAINT fk_reports_employee FOREIGN KEY (id_employee)
        REFERENCES employees (id_employee)
        ON UPDATE CASCADE
        ON DELETE RESTRICT
);

COMMENT ON TABLE reports IS 'Журнал сформированных отчетов';
COMMENT ON COLUMN reports.id_report IS 'Первичный ключ отчета';
COMMENT ON COLUMN reports.report_type IS 'Тип отчета (по продажам, по популярности, по выручке)';
COMMENT ON COLUMN reports.creation_date IS 'Дата и время формирования отчета';
COMMENT ON COLUMN reports.id_employee IS 'Внешний ключ: сотрудник, сформировавший отчет';

-- =====================================================================
-- ИНДЕКСЫ ДЛЯ ОПТИМИЗАЦИИ ВЫБОРКИ И ПОИСКА
-- =====================================================================
CREATE INDEX idx_games_genre ON games(id_genre);
CREATE INDEX idx_games_platform ON games(id_platform);
CREATE INDEX idx_games_publisher ON games(id_publisher);
CREATE INDEX idx_games_price ON games(price);
CREATE INDEX idx_orders_customer ON orders(id_customer);
CREATE INDEX idx_orders_employee ON orders(id_employee);
CREATE INDEX idx_orders_status ON orders(id_order_status);
CREATE INDEX idx_orders_date ON orders(order_date);
CREATE INDEX idx_order_positions_order ON order_positions(id_order);
CREATE INDEX idx_order_positions_game ON order_positions(id_game);
CREATE INDEX idx_reviews_game ON reviews(id_game);
CREATE INDEX idx_reviews_customer ON reviews(id_customer);

-- =====================================================================
-- ПРЕДСТАВЛЕНИЯ (VIEWS) ДЛЯ КАТАЛОГА И АНАЛИТИКИ
-- =====================================================================
CREATE VIEW vw_catalog_games AS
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
    COALESCE(ROUND(AVG(r.rating)::numeric, 1), 0.0) AS avg_rating,
    COUNT(r.id_review) AS reviews_count
FROM games g
INNER JOIN genres gn ON gn.id_genre = g.id_genre
INNER JOIN platforms pl ON pl.id_platform = g.id_platform
INNER JOIN publishers pb ON pb.id_publisher = g.id_publisher
LEFT JOIN reviews r ON r.id_game = g.id_game
GROUP BY g.id_game, gn.name, pl.name, pb.name;

-- =====================================================================
-- НАЧАЛЬНЫЕ ДАННЫЕ (ЗАПОЛНЕНИЕ ВСЕХ 14 ТАБЛИЦ, >= 3 ЗАПИСЕЙ В КАЖДОЙ)
-- =====================================================================

-- 1. Роли сотрудников
INSERT INTO employee_roles (role_name) VALUES
    ('Администратор'),
    ('Менеджер'),
    ('Старший менеджер');

-- 2. Статусы заказов
INSERT INTO order_statuses (status_name) VALUES
    ('Новый'),
    ('В обработке'),
    ('Оплачен'),
    ('Отправлен'),
    ('Выполнен'),
    ('Отменен');

-- 3. Способы оплаты
INSERT INTO payment_methods (method_name) VALUES
    ('Банковская карта'),
    ('Система быстрых платежей (СБП)'),
    ('Электронный кошелек'),
    ('При получении');

-- 4. Жанры видеоигр
INSERT INTO genres (name, description) VALUES
    ('Action/RPG', 'Ролевые игры с динамичной боевой системой в реальном времени'),
    ('Shooter', 'Шутеры от первого и третьего лица с высокой динамикой боя'),
    ('Strategy', 'Пошаговые глобальные стратегии и стратегии в реальном времени (RTS)'),
    ('Adventure', 'Приключенческие игры с упором на сюжет и исследование открытого мира'),
    ('Racing', 'Реалистичные автосимуляторы и аркадные гонки'),
    ('Sports', 'Спортивные симуляторы командных и индивидуальных видов спорта'),
    ('CRPG', 'Классические партийные ролевые игры с тактическими боями');

-- 5. Игровые платформы
INSERT INTO platforms (name, description) VALUES
    ('PC (Windows)', 'Персональные компьютеры под управлением ОС Windows 10/11'),
    ('PlayStation 5', 'Игровая консоль 9-го поколения от Sony Interactive Entertainment'),
    ('Xbox Series X/S', 'Игровая консоль 9-го поколения от корпорации Microsoft'),
    ('Nintendo Switch', 'Гибридная портативно-стационарная консоль от компании Nintendo');

-- 6. Страны
INSERT INTO countries (name) VALUES
    ('Япония'),
    ('США'),
    ('Польша'),
    ('Франция'),
    ('Россия'),
    ('Бельгия');

-- 7. Издатели
INSERT INTO publishers (name, contact_person, id_country) VALUES
    ('CD Projekt Red', 'Марчин Ивинский', 3),
    ('FromSoftware', 'Хидэтака Миядзаки', 1),
    ('Ubisoft', 'Ив Гиймо', 4),
    ('Electronic Arts', 'Эндрю Уилсон', 2),
    ('Bethesda Softworks', 'Тодд Говард', 2),
    ('Mundfish', 'Роберт Багратуни', 5),
    ('Larian Studios', 'Свен Винке', 6);

-- 8. Каталог видеоигр (12 позиций)
INSERT INTO games (title, article, price, age_rating, stock_quantity, id_genre, id_platform, id_publisher) VALUES
    ('Cyberpunk 2077: Ultimate Edition', 'GM-PC-001', 3990.00, '18+', 24, 1, 1, 1),
    ('Ведьмак 3: Дикая Охота – Полное издание', 'GM-PS5-002', 2490.00, '18+', 18, 1, 2, 1),
    ('Elden Ring: Shadow of the Erdtree Edition', 'GM-PS5-003', 4990.00, '16+', 15, 1, 2, 2),
    ('Atomic Heart: Золотое издание', 'GM-PC-004', 3190.00, '18+', 30, 2, 1, 6),
    ('Baldur''s Gate 3: Deluxe Edition', 'GM-PC-005', 4490.00, '18+', 21, 7, 1, 7),
    ('DOOM Eternal: Deluxe Edition', 'GM-XBX-006', 1990.00, '18+', 12, 2, 3, 5),
    ('Assassin''s Creed Mirage', 'GM-PS5-007', 3590.00, '16+', 9, 4, 2, 3),
    ('EA SPORTS FC 25', 'GM-PS5-008', 5490.00, '0+', 27, 6, 2, 4),
    ('Need for Speed Unbound', 'GM-XBX-009', 2790.00, '12+', 3, 5, 3, 4),
    ('Starfield: Constellation Edition', 'GM-PC-010', 4290.00, '16+', 11, 1, 1, 5),
    ('Mario + Rabbids Sparks of Hope', 'GM-NSW-011', 3290.00, '6+', 8, 3, 4, 3),
    ('Armored Core VI: Fires of Rubicon', 'GM-PC-012', 3690.00, '12+', 2, 2, 1, 2);

-- 9. Сотрудники магазина
-- Пароль администратора admin@gamestore.ru: admin123
-- Пароль менеджеров manager@gamestore.ru, petrov@gamestore.ru, volkov@gamestore.ru: manager123
INSERT INTO employees (last_name, first_name, middle_name, email, password_hash, id_role) VALUES
    ('Смирнов', 'Алексей', 'Викторович', 'admin@gamestore.ru', '240be518fabd2724ddb6f04eeb1da5967448d7e831c08c8fa822809f74c720a9', 1),
    ('Козлова', 'Елена', 'Сергеевна', 'manager@gamestore.ru', '866485796cfa8d7c0cf7111640205b83076433547577511d81f8030ae99ecea5', 2),
    ('Петров', 'Дмитрий', 'Андреевич', 'petrov@gamestore.ru', '866485796cfa8d7c0cf7111640205b83076433547577511d81f8030ae99ecea5', 2),
    ('Волков', 'Игорь', 'Олегович', 'volkov@gamestore.ru', '866485796cfa8d7c0cf7111640205b83076433547577511d81f8030ae99ecea5', 3);

-- 10. Клиенты магазина
-- Пароль всех демо-клиентов: client123
INSERT INTO customers (full_name, birth_date, email, phone, password_hash) VALUES
    ('Иванов Павел Сергеевич', '1999-05-14', 'ivanov@mail.ru', '+7 (913) 820-45-12', '186474c1f2c2f735a54c2cf82ee8e87f2a5cd30940e280029363fecedfc5328c'),
    ('Соколова Анна Дмитриевна', '2002-11-03', 'sokolova@yandex.ru', '+7 (923) 411-78-90', '186474c1f2c2f735a54c2cf82ee8e87f2a5cd30940e280029363fecedfc5328c'),
    ('Морозов Артём Николаевич', '2004-02-21', 'morozov@gmail.com', '+7 (952) 184-33-67', '186474c1f2c2f735a54c2cf82ee8e87f2a5cd30940e280029363fecedfc5328c'),
    ('Кузнецова Мария Игоревна', '2001-08-19', 'kuznetsova@mail.ru', '+7 (903) 955-12-04', '186474c1f2c2f735a54c2cf82ee8e87f2a5cd30940e280029363fecedfc5328c'),
    ('Лебедев Максим Денисович', '1997-12-10', 'lebedev@inbox.ru', '+7 (960) 971-23-88', '186474c1f2c2f735a54c2cf82ee8e87f2a5cd30940e280029363fecedfc5328c');

-- 11. Заказы
INSERT INTO orders (order_number, order_date, total_amount, id_customer, id_employee, id_order_status, id_payment_method) VALUES
    ('ORD-2026-0001', '2026-10-15 14:20:00', 7180.00, 1, 2, 5, 1),
    ('ORD-2026-0002', '2026-10-28 18:05:00', 4990.00, 2, 2, 5, 2),
    ('ORD-2026-0003', '2026-11-07 11:45:00', 6980.00, 3, 3, 5, 1),
    ('ORD-2026-0004', '2026-11-19 16:30:00', 5490.00, 4, 2, 4, 2),
    ('ORD-2026-0005', '2026-11-29 20:10:00', 8480.00, 1, 3, 5, 3),
    ('ORD-2026-0006', '2026-12-05 13:15:00', 3590.00, 5, 2, 2, 1),
    ('ORD-2026-0007', '2026-12-08 17:50:00', 6480.00, 2, NULL, 1, 2);

-- 12. Позиции заказов
INSERT INTO order_positions (quantity, price, id_game, id_order) VALUES
    (1, 3990.00, 1, 1),
    (1, 3190.00, 4, 1),
    (1, 4990.00, 3, 2),
    (1, 2490.00, 2, 3),
    (1, 4490.00, 5, 3),
    (1, 5490.00, 8, 4),
    (1, 4490.00, 5, 5),
    (2, 1995.00, 6, 5),
    (1, 3590.00, 7, 6),
    (1, 3190.00, 4, 7),
    (1, 3290.00, 11, 7);

-- 13. Отзывы и оценки покупателей
INSERT INTO reviews (rating, review_text, review_date, id_customer, id_game) VALUES
    (5, 'Потрясающая атмосфера Найт-Сити и отличное дополнение Phantom Liberty! Оптимизация на высоте.', '2026-10-18 19:40:00', 1, 1),
    (5, 'Отличный отечественный шутер с уникальным визуальным стилем и саундтреком.', '2026-10-20 21:15:00', 1, 4),
    (5, 'Шедевр от FromSoftware. Дополнение огромное, боссы сложные и запоминающиеся.', '2026-11-01 15:10:00', 2, 3),
    (5, 'Лучшая партийная RPG десятилетия! Огромная вариативность диалогов и квестов.', '2026-11-12 22:05:00', 3, 5),
    (5, 'Легендарная игра, на PS5 работает в 60 FPS с быстрыми загрузками.', '2026-11-14 13:50:00', 3, 2),
    (4, 'Хороший футбольный симулятор, новый режим Rush очень увлекательный.', '2026-11-24 18:30:00', 4, 8),
    (4, 'Ураганный экшен и отличный саундтрек, прошёл на одном дыхании.', '2026-12-02 20:00:00', 1, 6);

-- 14. Журнал сформированных отчетов
INSERT INTO reports (report_type, creation_date, id_employee) VALUES
    ('Отчет по продажам за октябрь 2026 г.', '2026-11-01 09:30:00', 1),
    ('Отчет по популярности видеоигр (Топ-10)', '2026-11-15 14:00:00', 1),
    ('Отчет по выручке за ноябрь 2026 г.', '2026-12-01 10:15:00', 1),
    ('Отчет по обработанным заказам менеджера', '2026-12-07 16:45:00', 2);
